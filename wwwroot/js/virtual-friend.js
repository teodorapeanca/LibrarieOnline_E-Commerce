document.addEventListener("DOMContentLoaded", function () {

    const microphoneButton = document.getElementById("microphoneButton");
    const microphoneButtonText = document.getElementById("microphoneButtonText");
    const microphoneStatus = document.getElementById("microphoneStatus");
    const queryInput = document.getElementById("query");
    const chatForm = document.getElementById("chatForm");
    const chatWindow = document.getElementById("chatWindow");
    const sendButton = document.getElementById("sendButton");
    const resetButton = document.getElementById("resetButton");
    const replayButton = document.getElementById("replayResponseButton");

    if (!microphoneButton ||
        !microphoneButtonText ||
        !microphoneStatus ||
        !queryInput ||
        !chatForm ||
        !chatWindow ||
        !sendButton ||
        !resetButton) {

        return;
    }

    const securityToken = chatForm.querySelector(
        "input[name='__RequestVerificationToken']"
    );

    const transcriptionUrl =
        microphoneButton.dataset.transcriptionUrl;

    const pendingKey = "virtualFriendAudioPending";
    const voiceSentKey = "virtualFriendVoiceSent";

    let voiceMessageReady = false;

    let mediaRecorder = null;
    let microphoneStream = null;
    let audioChunks = [];

    let isRecording = false;
    let isProcessing = false;
    let pageLeaving = false;

    let recordingTimer = null;
    let transcriptionRequest = null;

    let audioContext = null;
    let analyser = null;
    let microphoneSource = null;
    let silenceTimer = null;

    let speechDetected = false;
    let lastSpeechTime = 0;
    let speechFrames = 0;

    const maxRecordingTime = 60000;
    const maxAudioSize = 10 * 1024 * 1024;

    const silenceDuration = 5000;
    const voiceThreshold = 0.015;

    function cleanText(text) {

        return (text || "")
            .replace(/\p{Extended_Pictographic}/gu, "")
            .replace(/\s+/g, " ")
            .trim();
    }

    function configureAudio(element, text) {

        if (!element || !cleanText(text)) {
            return;
        }

        element.setAttribute(
            "data-audio",
            cleanText(text)
        );

        if (!element.matches(
            "a, button, input, textarea, select"
        )) {

            element.setAttribute("tabindex", "0");
        }
    }

    // ACCESIBILITATEA CARTILOR RECOMANDATE

    document.querySelectorAll("main .card.h-100")
        .forEach(function (card) {

            const titleElement =
                card.querySelector(".card-title");

            if (!titleElement) return;

            const title =
                cleanText(titleElement.textContent);

            const cover =
                card.querySelector(".card-img-top");

            const author =
                card.querySelector(".card-body p.text-muted");

            const description =
                card.querySelector(".card-body p.small");

            const price =
                card.querySelector(".card-body p.fw-bold");

            const stock =
                card.querySelector(
                    ".card-body span.text-success, " +
                    ".card-body span.text-warning"
                );

            const detailsButton =
                card.querySelector(".card-body a.btn");

            const authorText = author
                ? cleanText(author.textContent)
                : "Autor necunoscut";

            const priceText = price
                ? cleanText(price.textContent)
                : "";

            let stockText = "";

            if (stock) {

                const text = cleanText(stock.textContent);

                if (text.startsWith("În stoc:")) {

                    const quantity = Number(
                        text.replace("În stoc:", "").trim()
                    );

                    stockText = quantity === 1
                        ? "Un exemplar disponibil în stoc."
                        : quantity +
                        " exemplare disponibile în stoc.";

                } else {

                    stockText =
                        "Cartea este disponibilă prin precomandă.";
                }
            }

            configureAudio(
                titleElement,
                "Titlul cărții este " + title + "."
            );

            configureAudio(
                author,
                "Autorul cărții: " + authorText + "."
            );

            if (description) {

                configureAudio(
                    description,
                    "Descrierea cărții: " +
                    cleanText(description.textContent)
                );
            }

            configureAudio(
                price,
                "Prețul cărții este de " +
                priceText + "."
            );

            configureAudio(stock, stockText);

            configureAudio(
                cover,
                "Cartea " + title +
                ", de " + authorText +
                ". Prețul este de " +
                priceText + ". " +
                stockText
            );

            configureAudio(
                detailsButton,
                "Vezi detaliile cărții " +
                title + "."
            );
        });

    // CITIREA AUTOMATA A RASPUNSULUI

    const pendingResponse =
        sessionStorage.getItem(pendingKey) === "true";

    sessionStorage.removeItem(pendingKey);

    if (pendingResponse &&
        sessionStorage.getItem(
            "audioAccessibility"
        ) === "true") {

        const messages = chatWindow.querySelectorAll(
            ".ai-message-content"
        );

        const lastMessage =
            messages[messages.length - 1];

        if (messages.length > 1 &&
            lastMessage &&
            lastMessage.closest(".ai-assistant-message") &&
            !document.querySelector(
                "main .alert-danger, main .alert-warning"
            )) {

            lastMessage.setAttribute(
                "data-audio-autoplay",
                "true"
            );

        } else {

            sessionStorage.removeItem(voiceSentKey);
        }

    } else {

        sessionStorage.removeItem(voiceSentKey);
    }

    // REASCULTAREA ULTIMULUI RASPUNS

    if (replayButton) {

        replayButton.addEventListener(
            "click",
            async function () {

                if (isRecording || isProcessing) {
                    return;
                }

                await window.librarieAudio?.replayResponse();
            }
        );
    }

    // CONVERSATIE NOUA

    if (resetButton.form) {

        resetButton.form.addEventListener(
            "submit",
            function (event) {

                if (isRecording || isProcessing) {

                    event.preventDefault();
                    return;
                }

                sessionStorage.removeItem(pendingKey);
                sessionStorage.removeItem(voiceSentKey);

                window.librarieAudio?.stop();
            }
        );
    }
    // STAREA MICROFONULUI

    function showStatus(message, isError = false) {

        microphoneStatus.textContent = message;

        microphoneStatus.classList.toggle(
            "text-danger",
            isError
        );

        microphoneStatus.classList.toggle(
            "text-muted",
            !isError
        );
    }

    function updateMicrophoneButton() {

        microphoneButton.classList.toggle(
            "btn-danger",
            isRecording
        );

        microphoneButton.classList.toggle(
            "btn-outline-primary",
            !isRecording
        );

        microphoneButton.setAttribute(
            "aria-pressed",
            String(isRecording)
        );

        let label;

        if (isRecording) {

            label = "Oprește înregistrarea";

        } else if (isProcessing) {

            label = "Se procesează...";

        } else {

            label = "Vorbește";
        }

        microphoneButtonText.textContent = label;
        microphoneButton.title = label;

        microphoneButton.setAttribute(
            "aria-label",
            label
        );

        microphoneButton.disabled = isProcessing;

        sendButton.disabled =
            isRecording || isProcessing;

        resetButton.disabled =
            isRecording || isProcessing;

        if (replayButton) {

            replayButton.disabled =
                isRecording || isProcessing;
        }
    }

    // ELIBERAREA RESURSELOR AUDIO

    function stopSilenceDetection() {

        if (silenceTimer !== null) {

            clearInterval(silenceTimer);
            silenceTimer = null;
        }

        if (microphoneSource) {

            microphoneSource.disconnect();
            microphoneSource = null;
        }

        if (analyser) {

            analyser.disconnect();
            analyser = null;
        }

        if (audioContext) {

            const context = audioContext;

            audioContext = null;

            if (context.state !== "closed") {

                context.close().catch(function () { });
            }
        }
    }

    function releaseMicrophone() {

        stopSilenceDetection();

        if (microphoneStream) {

            microphoneStream.getTracks()
                .forEach(function (track) {

                    track.stop();
                });

            microphoneStream = null;
        }
    }

    // SEMNAL SONOR LA PORNIRE

    async function playStartSignal() {

        if (!audioContext ||
            audioContext.state !== "running" ||
            !window.librarieAudio?.isEnabled()) {

            return;
        }

        const oscillator =
            audioContext.createOscillator();

        const gain =
            audioContext.createGain();

        oscillator.type = "sine";
        oscillator.frequency.value = 650;

        const now = audioContext.currentTime;

        gain.gain.setValueAtTime(0.06, now);

        gain.gain.exponentialRampToValueAtTime(
            0.001,
            now + 0.12
        );

        oscillator.connect(gain);

        gain.connect(audioContext.destination);

        await new Promise(function (resolve) {

            oscillator.onended = function () {

                oscillator.disconnect();
                gain.disconnect();

                resolve();
            };

            oscillator.start();

            oscillator.stop(now + 0.12);
        });
    }

    // PREGATIREA DETECTARII LINISTII

    async function prepareSilenceDetection() {

        const AudioContextClass =
            window.AudioContext ||
            window.webkitAudioContext;

        if (!AudioContextClass) {
            return false;
        }

        try {

            audioContext = new AudioContextClass();

            await audioContext.resume();

            if (audioContext.state !== "running") {

                stopSilenceDetection();
                return false;
            }

            analyser = audioContext.createAnalyser();

            analyser.fftSize = 2048;

            microphoneSource =
                audioContext.createMediaStreamSource(
                    microphoneStream
                );

            microphoneSource.connect(analyser);

            return true;

        } catch (error) {

            console.error(
                "Detectarea liniștii nu este disponibilă:",
                error
            );

            stopSilenceDetection();

            return false;
        }
    }

    // DETECTAREA CELOR 5 SECUNDE DE LINISTE

    function startSilenceDetection() {

        if (!analyser) return;

        speechDetected = false;
        speechFrames = 0;
        lastSpeechTime = performance.now();

        const samples =
            new Float32Array(analyser.fftSize);

        silenceTimer = setInterval(function () {

            if (!isRecording || !analyser) {
                return;
            }

            analyser.getFloatTimeDomainData(samples);

            let sum = 0;

            for (let i = 0; i < samples.length; i++) {

                sum += samples[i] * samples[i];
            }

            const rms = Math.sqrt(
                sum / samples.length
            );

            const now = performance.now();

            if (rms >= voiceThreshold) {

                speechFrames++;

                if (speechFrames >= 3) {

                    speechDetected = true;
                }

                if (speechDetected) {

                    lastSpeechTime = now;
                }

            } else {

                speechFrames = 0;
            }

            if (speechDetected &&
                now - lastSpeechTime >= silenceDuration) {

                stopRecording();
            }

        }, 100);
    }

    // OPRIREA INREGISTRARII

    function stopRecording() {

        clearTimeout(recordingTimer);

        stopSilenceDetection();

        if (mediaRecorder &&
            mediaRecorder.state !== "inactive") {

            isRecording = false;
            isProcessing = true;

            updateMicrophoneButton();

            mediaRecorder.stop();
        }
    }

    // PORNIREA INREGISTRARII

    async function startRecording() {

        if (!navigator.mediaDevices ||
            !navigator.mediaDevices.getUserMedia ||
            !window.MediaRecorder) {

            const message =
                "Browserul nu permite înregistrarea audio.";

            showStatus(message, true);

            await window.librarieAudio?.announce(message);

            return;
        }

        try {

            isProcessing = true;

            updateMicrophoneButton();

            window.librarieAudio?.beginRecording();

            showStatus(
                "Se solicită accesul la microfon..."
            );

            microphoneStream =
                await navigator.mediaDevices.getUserMedia({

                    audio: {
                        echoCancellation: true,
                        noiseSuppression: true,
                        autoGainControl: true
                    }
                });

            if (pageLeaving) {

                releaseMicrophone();
                return;
            }

            audioChunks = [];

            const supportedFormats = [
                "audio/webm;codecs=opus",
                "audio/webm",
                "audio/ogg;codecs=opus",
                "audio/mp4"
            ];

            const selectedFormat =
                supportedFormats.find(function (format) {

                    return MediaRecorder.isTypeSupported(
                        format
                    );
                });

            const recorder = selectedFormat

                ? new MediaRecorder(
                    microphoneStream,
                    { mimeType: selectedFormat }
                )

                : new MediaRecorder(microphoneStream);

            mediaRecorder = recorder;

            let recordingFailed = false;

            recorder.addEventListener(
                "dataavailable",
                function (event) {

                    if (event.data.size > 0) {

                        audioChunks.push(event.data);
                    }
                }
            );

            recorder.addEventListener(
                "stop",
                async function () {

                    clearTimeout(recordingTimer);

                    releaseMicrophone();

                    if (recordingFailed || pageLeaving) {
                        return;
                    }

                    isRecording = false;
                    isProcessing = true;

                    updateMicrophoneButton();

                    showStatus(
                        "Se transformă mesajul vocal în text..."
                    );

                    const audioBlob = new Blob(
                        audioChunks,
                        {
                            type: recorder.mimeType
                                || "audio/webm"
                        }
                    );

                    audioChunks = [];

                    await transcribeAudio(audioBlob);
                }
            );

            recorder.addEventListener(
                "error",
                async function () {

                    recordingFailed = true;

                    clearTimeout(recordingTimer);

                    releaseMicrophone();

                    window.librarieAudio?.cancelRecording();

                    isRecording = false;
                    isProcessing = true;

                    updateMicrophoneButton();

                    const message =
                        "A apărut o eroare la înregistrare.";

                    showStatus(message, true);

                    try {

                        if (!pageLeaving) {

                            await window.librarieAudio?.announce(
                                message
                            );
                        }

                    } finally {

                        isProcessing = false;

                        updateMicrophoneButton();
                    }
                }
            );

            const silenceDetectionAvailable =
                await prepareSilenceDetection();

            if (silenceDetectionAvailable) {

                await playStartSignal();
            }

            if (pageLeaving || recordingFailed) {

                releaseMicrophone();

                window.librarieAudio?.cancelRecording();

                return;
            }

            recorder.start();

            isRecording = true;
            isProcessing = false;

            updateMicrophoneButton();

            if (silenceDetectionAvailable) {

                showStatus(
                    "Microfon activ. Înregistrarea se oprește " +
                    "automat după 5 secunde de liniște."
                );

                startSilenceDetection();

            } else {

                showStatus(
                    "Microfon activ. Oprește manual înregistrarea."
                );
            }

            recordingTimer = setTimeout(
                stopRecording,
                maxRecordingTime
            );

        } catch (error) {

            releaseMicrophone();

            window.librarieAudio?.cancelRecording();

            isRecording = false;
            isProcessing = true;

            updateMicrophoneButton();

            let message;

            if (error.name === "NotAllowedError") {

                message =
                    "Trebuie să permiți accesul la microfon.";

            } else if (error.name === "NotFoundError") {

                message =
                    "Nu a fost detectat niciun microfon.";

            } else {

                message =
                    "Microfonul nu a putut fi pornit.";
            }

            showStatus(message, true);

            console.error(
                "Eroare microfon:",
                error
            );

            try {

                if (!pageLeaving) {

                    await window.librarieAudio?.announce(
                        message
                    );
                }

            } finally {

                isProcessing = false;

                updateMicrophoneButton();
            }
        }
    }
    // TRANSCRIEREA MESAJULUI VOCAL

    async function transcribeAudio(audioBlob) {

        let success = false;
        let errorMessage = "";

        try {

            if (audioBlob.size === 0) {

                throw new Error(
                    "Înregistrarea audio este goală."
                );
            }

            if (audioBlob.size > maxAudioSize) {

                throw new Error(
                    "Înregistrarea audio este prea mare."
                );
            }

            if (!securityToken) {

                throw new Error(
                    "Tokenul de securitate lipsește."
                );
            }

            if (!transcriptionUrl) {

                throw new Error(
                    "Adresa serviciului vocal lipsește."
                );
            }

            const formData = new FormData();

            formData.append(
                "audio",
                audioBlob,
                "recording.audio"
            );

            transcriptionRequest =
                new AbortController();

            const response = await fetch(
                transcriptionUrl,
                {
                    method: "POST",

                    credentials: "same-origin",

                    headers: {

                        "RequestVerificationToken":
                            securityToken.value
                    },

                    body: formData,

                    signal:
                        transcriptionRequest.signal
                }
            );

            if (response.redirected) {

                throw new Error(
                    "Sesiunea a expirat. Autentifică-te din nou."
                );
            }

            const contentType =
                response.headers.get("content-type") || "";

            if (!contentType.includes("application/json")) {

                throw new Error(
                    "Serviciul vocal a returnat un răspuns invalid."
                );
            }

            const result = await response.json();

            if (!response.ok) {

                throw new Error(
                    result.message ||
                    "Mesajul vocal nu a putut fi transcris."
                );
            }

            const recognizedText =
                (result.text || "").trim();

            if (!recognizedText) {

                throw new Error(
                    "Nu a fost detectat niciun mesaj vocal."
                );
            }

            if (pageLeaving) return;

            const existingText =
                queryInput.value.trim();

            const completeText = existingText

                ? existingText + " " + recognizedText

                : recognizedText;

            queryInput.value =
                completeText.substring(0, 1000);

            queryInput.dispatchEvent(
                new Event("input", {
                    bubbles: true
                })
            );

            voiceMessageReady = true;

            success = true;

            if (completeText.length > 1000) {

                showStatus(
                    "Textul a fost limitat la 1000 de caractere."
                );

            } else {

                showStatus(
                    "Mesajul a fost transcris. " +
                    "Acum îl poți trimite prietenului virtual."
                );
            }

        } catch (error) {

            if (error.name !== "AbortError" &&
                !pageLeaving) {

                errorMessage =
                    error.message ||
                    "Serviciul vocal nu este disponibil.";

                showStatus(errorMessage, true);

                console.error(
                    "Eroare transcriere:",
                    error
                );
            }

        } finally {

            transcriptionRequest = null;

            try {

                if (!pageLeaving) {

                    if (success) {

                        // Mesajul vocal este redat inainte
                        // de activarea butonului Trimite.

                        await window.librarieAudio?.finishRecording(
                            true
                        );

                    } else {

                        window.librarieAudio?.cancelRecording();

                        if (errorMessage) {

                            await window.librarieAudio?.announce(
                                errorMessage
                            );
                        }
                    }

                } else {

                    window.librarieAudio?.cancelRecording();
                }

            } finally {

                isProcessing = false;

                updateMicrophoneButton();

                // Focalizare automata pe butonul Trimite.

                if (success && !pageLeaving) {

                    sendButton.focus();
                }
            }
        }
    }

    // APASAREA BUTONULUI VORBESTE

    microphoneButton.addEventListener(
        "click",
        async function () {

            if (isProcessing || pageLeaving) {
                return;
            }

            if (isRecording) {

                stopRecording();

            } else {

                await startRecording();
            }
        }
    );

    // VERIFICAREA MESAJULUI

    queryInput.addEventListener(
        "input",
        function () {

            if (!queryInput.value.trim()) {

                voiceMessageReady = false;
            }
        }
    );

    // TRIMITEREA MESAJULUI

    chatForm.addEventListener(
        "submit",
        function (event) {

            if (isRecording || isProcessing) {

                event.preventDefault();

                event.stopImmediatePropagation();

                return;
            }

            if (!queryInput.value.trim()) {

                event.preventDefault();

                event.stopImmediatePropagation();

                return;
            }

            const audioEnabled =
                sessionStorage.getItem(
                    "audioAccessibility"
                ) === "true";

            if (audioEnabled) {

                sessionStorage.setItem(
                    pendingKey,
                    "true"
                );

                if (voiceMessageReady) {

                    sessionStorage.setItem(
                        voiceSentKey,
                        "true"
                    );

                } else {

                    sessionStorage.removeItem(
                        voiceSentKey
                    );
                }

            } else {

                sessionStorage.removeItem(pendingKey);

                sessionStorage.removeItem(voiceSentKey);
            }

            window.librarieAudio?.stop();

        },
        true
    );

    // ELIBERAREA RESURSELOR LA PARASIREA PAGINII

    window.addEventListener(
        "pagehide",
        function () {

            pageLeaving = true;

            clearTimeout(recordingTimer);

            window.librarieAudio?.cancelRecording();

            stopSilenceDetection();

            if (mediaRecorder &&
                mediaRecorder.state !== "inactive") {

                mediaRecorder.stop();
            }

            releaseMicrophone();

            if (transcriptionRequest) {

                transcriptionRequest.abort();
            }
        }
    );

    updateMicrophoneButton();

});