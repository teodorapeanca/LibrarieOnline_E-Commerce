document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("checkoutForm");

    if (!form) return;

    const addressInput =
        document.getElementById("DeliveryAddress");

    const microphoneButton =
        document.getElementById("addressMicrophoneButton");

    const microphoneText =
        document.getElementById("addressMicrophoneButtonText");

    const sendAddressButton =
        document.getElementById("sendAddressButton");

    const status =
        document.getElementById("addressMicrophoneStatus");

    const audioToggle =
        document.getElementById("audioAccessibilityToggle");

    if (!addressInput ||
        !microphoneButton ||
        !microphoneText ||
        !sendAddressButton ||
        !status) {

        return;
    }

    const securityToken = form.querySelector(
        "input[name='__RequestVerificationToken']"
    );

    const transcriptionUrl =
        microphoneButton.dataset.transcriptionUrl;

    const repeatDelay = 10000;
    const silenceDuration = 5000;
    const voiceThreshold = 0.015;
    const maxRecordingTime = 60000;
    const maxAudioSize = 10 * 1024 * 1024;

    let repeatTimer = null;
    let activeTarget = null;
    let generation = 0;

    let isRecording = false;
    let isProcessing = false;
    let pageLeaving = false;

    let pendingAddress = "";

    let mediaRecorder = null;
    let microphoneStream = null;
    let audioChunks = [];

    let audioContext = null;
    let analyser = null;
    let microphoneSource = null;

    let silenceTimer = null;
    let recordingTimer = null;
    let transcriptionRequest = null;

    let speechDetected = false;
    let speechFrames = 0;
    let lastSpeechTime = 0;

    // ==================================================
    // ACCESIBILITATE AUDIO
    // ==================================================

    function isAudioEnabled() {

        return window.librarieAudio?.isEnabled() === true;
    }

    async function speak(text) {

        if (!isAudioEnabled() || pageLeaving) return;

        await window.librarieAudio?.announce(text);
    }

    function cancelReminder(stopAudio = false) {

        generation++;

        clearTimeout(repeatTimer);

        repeatTimer = null;
        activeTarget = null;

        if (stopAudio) {

            window.librarieAudio?.stop();
        }
    }

    async function startReminder(target, message, repeat) {

        if (!isAudioEnabled() ||
            isRecording ||
            isProcessing ||
            pageLeaving) {

            return;
        }

        if (activeTarget === target) return;

        cancelReminder(true);

        activeTarget = target;

        const currentGeneration = generation;

        async function readInstruction() {

            if (generation !== currentGeneration ||
                activeTarget !== target ||
                !isAudioEnabled() ||
                isRecording ||
                isProcessing ||
                pageLeaving) {

                return;
            }

            await speak(message);

            if (repeat &&
                generation === currentGeneration &&
                activeTarget === target &&
                isAudioEnabled()) {

                repeatTimer = setTimeout(
                    readInstruction,
                    repeatDelay
                );
            }
        }

        await readInstruction();
    }

    // ==================================================
    // INDICATII PENTRU MOUSE SI TASTATURA
    // ==================================================

    function configureInstruction(
        element,
        message,
        repeat = false,
        focusElement = element
    ) {

        if (!element || !focusElement) return;

        element.addEventListener(
            "mouseenter",
            function () {

                startReminder(element, message, repeat);
            }
        );

        element.addEventListener(
            "mouseleave",
            function () {

                if (activeTarget === element) {

                    cancelReminder(true);
                }
            }
        );

        focusElement.addEventListener(
            "focus",
            function () {

                startReminder(element, message, repeat);
            }
        );

        focusElement.addEventListener(
            "blur",
            function () {

                if (activeTarget === element) {

                    cancelReminder(true);
                }
            }
        );
    }

    // ==================================================
    // TITLURILE SECTIUNILOR
    // ==================================================

    form.querySelectorAll("h5.card-title")
        .forEach(function (title) {

            const text = title.textContent.trim();

            if (text.includes("Modalitatea de livrare")) {

                title.setAttribute("tabindex", "0");

                configureInstruction(
                    title,
                    "Apasă pe unul dintre cele două butoane " +
                    "de mai jos pentru a selecta metoda de livrare."
                );
            }

            if (text.includes("Modalitatea de plată")) {

                title.setAttribute("tabindex", "0");

                configureInstruction(
                    title,
                    "Apasă pe unul dintre cele două butoane " +
                    "de mai jos pentru a selecta metoda de plată."
                );
            }
        });

    // ==================================================
    // OPTIUNILE DE LIVRARE SI PLATA
    // ==================================================

    const options = [

        {
            id: "livrareDomiciliu",

            instruction:
                "Apasă aici pentru a selecta livrarea la domiciliu.",

            confirmation:
                "Ați selectat livrarea la domiciliu."
        },

        {
            id: "livrareEasybox",

            instruction:
                "Apasă aici pentru a selecta livrarea la easybox.",

            confirmation:
                "Ați selectat livrarea la easybox."
        },

        {
            id: "plataRamburs",

            instruction:
                "Apasă aici pentru a selecta plata ramburs, la livrare.",

            confirmation:
                "Ați selectat plata ramburs."
        },

        {
            id: "plataCard",

            instruction:
                "Apasă aici pentru a selecta plata cu cardul.",

            confirmation:
                "Ați selectat plata cu cardul."
        }
    ];

    const radioInputs = [];

    options.forEach(function (option) {

        const input = document.getElementById(option.id);

        if (!input) return;

        radioInputs.push(input);

        const container = input.closest(".form-check");

        if (!container) return;

        configureInstruction(
            container,
            option.instruction,
            true,
            input
        );

        let lastConfirmation = -Infinity;

        function confirmSelection() {

            if (!input.checked ||
                !isAudioEnabled() ||
                isRecording ||
                isProcessing) {

                return;
            }

            const now = performance.now();

            if (now - lastConfirmation < 300) return;

            lastConfirmation = now;

            cancelReminder(true);

            speak(option.confirmation);
        }

        input.addEventListener(
            "click",
            confirmSelection
        );

        input.addEventListener(
            "change",
            confirmSelection
        );
    });

    // ==================================================
    // INDICATII PENTRU ADRESA
    // ==================================================

    configureInstruction(
        addressInput,

        "Apasă aici pentru a tasta adresa. " +
        "Mai jos poți apăsa pe microfon pentru a rosti adresa."
    );

    configureInstruction(
        microphoneButton,

        "Apasă aici pentru a începe să rostești adresa.",

        true
    );

    configureInstruction(
        sendAddressButton,

        "Apasă aici pentru a trimite înregistrarea audio cu adresa.",

        true
    );

    addressInput.addEventListener(
        "click",
        function () {

            cancelReminder(true);
        }
    );

    addressInput.addEventListener(
        "input",
        function () {

            if (!isProcessing) {

                pendingAddress = "";

                sendAddressButton.disabled = true;
            }
        }
    );

    ["livrareDomiciliu", "livrareEasybox"]
        .forEach(function (id) {

            const input = document.getElementById(id);

            if (!input) return;

            input.addEventListener(
                "change",
                function () {

                    pendingAddress = "";

                    sendAddressButton.disabled = true;

                    showStatus("");
                }
            );
        });
    // ==================================================
    // STAREA MICROFONULUI
    // ==================================================

    function showStatus(message, isError = false) {

        status.textContent = message;

        status.classList.toggle(
            "text-danger",
            isError
        );

        status.classList.toggle(
            "text-muted",
            !isError
        );
    }

    function updateControls() {

        const busy = isRecording || isProcessing;

        microphoneButton.disabled = isProcessing;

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

            label = "Rostește adresa";
        }

        microphoneText.textContent = label;

        microphoneButton.title = label;

        microphoneButton.setAttribute(
            "aria-label",
            label
        );

        sendAddressButton.disabled =
            busy || !pendingAddress;

        addressInput.readOnly = busy;

        radioInputs.forEach(function (input) {

            input.disabled = busy;
        });
    }

    // ==================================================
    // ELIBERAREA RESURSELOR AUDIO
    // ==================================================

    function stopSilenceDetection() {

        clearInterval(silenceTimer);

        silenceTimer = null;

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

    // ==================================================
    // SEMNAL SONOR - MODELUL PRIETENULUI VIRTUAL
    // ==================================================

    async function playStartSignal() {

        if (!audioContext ||
            audioContext.state !== "running" ||
            !window.librarieAudio?.isEnabled()) {

            return false;
        }

        const oscillator =
            audioContext.createOscillator();

        const gain =
            audioContext.createGain();

        oscillator.type = "sine";

        oscillator.frequency.value = 650;

        const now = audioContext.currentTime;

        gain.gain.setValueAtTime(
            0.06,
            now
        );

        gain.gain.exponentialRampToValueAtTime(
            0.001,
            now + 0.12
        );

        oscillator.connect(gain);

        gain.connect(audioContext.destination);

        return await new Promise(function (resolve) {

            let finished = false;

            let timeout;

            function finish(success) {

                if (finished) return;

                finished = true;

                clearTimeout(timeout);

                oscillator.disconnect();

                gain.disconnect();

                resolve(success);
            }

            oscillator.onended = function () {

                finish(true);
            };

            timeout = setTimeout(function () {

                try {

                    oscillator.stop();

                } catch (error) {

                    // Oscilatorul poate fi deja oprit.
                }

                finish(false);

            }, 2000);

            oscillator.start();

            oscillator.stop(now + 0.12);
        });
    }

    // ==================================================
    // PREGATIREA DETECTARII LINISTII
    // ==================================================

    async function prepareSilenceDetection() {

        const AudioContextClass =
            window.AudioContext ||
            window.webkitAudioContext;

        if (!AudioContextClass) {

            return false;
        }

        try {

            audioContext = new AudioContextClass();

            await Promise.race([

                audioContext.resume(),

                new Promise(function (resolve) {

                    setTimeout(resolve, 1500);
                })
            ]);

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

    // ==================================================
    // DETECTAREA CELOR 5 SECUNDE DE LINISTE
    // ==================================================

    function startSilenceDetection() {

        if (!analyser) return;

        speechDetected = false;

        speechFrames = 0;

        lastSpeechTime = performance.now();

        const samples =
            new Float32Array(analyser.fftSize);

        silenceTimer = setInterval(function () {

            if (!isRecording || !analyser) return;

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

    // ==================================================
    // OPRIREA INREGISTRARII
    // ==================================================

    function stopRecording() {

        clearTimeout(recordingTimer);

        stopSilenceDetection();

        if (mediaRecorder &&
            mediaRecorder.state !== "inactive") {

            isRecording = false;

            isProcessing = true;

            updateControls();

            mediaRecorder.stop();
        }
    }

    // ==================================================
    // TRATAREA ERORILOR
    // ==================================================

    async function handleRecordingError(message) {

        clearTimeout(recordingTimer);

        releaseMicrophone();

        window.librarieAudio?.cancelRecording();

        isRecording = false;

        isProcessing = true;

        pendingAddress = "";

        updateControls();

        showStatus(message, true);

        try {

            await speak(message);

        } finally {

            isProcessing = false;

            updateControls();
        }
    }

    // ==================================================
    // PORNIREA INREGISTRARII
    // ==================================================

    async function startRecording() {

        if (!navigator.mediaDevices ||
            !navigator.mediaDevices.getUserMedia ||
            !window.MediaRecorder) {

            await handleRecordingError(
                "Browserul nu permite înregistrarea audio."
            );

            return;
        }

        try {

            cancelReminder(true);

            pendingAddress = "";

            isProcessing = true;

            updateControls();

            // ==========================================
            // CONFIRMAREA VOCALA INAINTEA MICROFONULUI
            // ==========================================

            await speak(
                "Ați apăsat pe microfon. " +
                "Puteți începe să spuneți adresa " +
                "după semnalul sonor."
            );

            if (pageLeaving) return;

            window.librarieAudio?.beginRecording();

            // ==========================================
            // PREGATIREA MICROFONULUI
            // ==========================================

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

                window.librarieAudio?.cancelRecording();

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

            // ==========================================
            // COLECTAREA DATELOR AUDIO
            // ==========================================

            recorder.addEventListener(
                "dataavailable",
                function (event) {

                    if (event.data.size > 0) {

                        audioChunks.push(event.data);
                    }
                }
            );

            // ==========================================
            // FINALIZAREA INREGISTRARII
            // ==========================================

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

                    updateControls();

                    showStatus(
                        "Se transformă adresa în text..."
                    );

                    const audioBlob = new Blob(
                        audioChunks,
                        {
                            type: recorder.mimeType ||
                                "audio/webm"
                        }
                    );

                    audioChunks = [];

                    await transcribeAddress(audioBlob);
                }
            );

            recorder.addEventListener(
                "error",
                async function () {

                    recordingFailed = true;

                    await handleRecordingError(
                        "A apărut o eroare la înregistrare."
                    );
                }
            );

            // ==========================================
            // CONTEXT AUDIO SI SEMNAL SONOR
            // ==========================================

            const silenceDetectionAvailable =
                await prepareSilenceDetection();

            let signalPlayed = false;

            if (silenceDetectionAvailable &&
                isAudioEnabled()) {

                signalPlayed = await playStartSignal();
            }

            // Mesaj alternativ daca browserul nu
            // permite redarea semnalului sonor.

            if (!signalPlayed &&
                isAudioEnabled() &&
                !pageLeaving &&
                !recordingFailed) {

                window.librarieAudio?.cancelRecording();

                await speak(
                    "Puteți începe să rostiți adresa acum."
                );

                window.librarieAudio?.beginRecording();
            }

            if (pageLeaving || recordingFailed) {

                releaseMicrophone();

                window.librarieAudio?.cancelRecording();

                return;
            }

            // ==========================================
            // INCEPEREA EFECTIVA A INREGISTRARII
            // ==========================================

            recorder.start();

            isRecording = true;

            isProcessing = false;

            updateControls();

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

            console.error("Eroare microfon:", error);

            let message;

            if (error.name === "NotAllowedError") {

                message =
                    "Trebuie să permiteți accesul la microfon.";

            } else if (error.name === "NotFoundError") {

                message =
                    "Nu a fost detectat niciun microfon.";

            } else {

                message =
                    "Microfonul nu a putut fi pornit.";
            }

            await handleRecordingError(message);
        }
    }
    // ==================================================
    // TRANSCRIEREA ADRESEI CU WHISPER
    // ==================================================

    async function transcribeAddress(audioBlob) {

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

            if (!securityToken || !transcriptionUrl) {

                throw new Error(
                    "Serviciul de recunoaștere vocală nu este configurat."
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
                    "Sesiunea a expirat. Autentificați-vă din nou."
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
                    "Adresa nu a putut fi transcrisă."
                );
            }

            const recognizedText =
                (result.text || "").trim();

            if (!recognizedText) {

                throw new Error(
                    "Nu a fost detectată nicio adresă."
                );
            }

            if (pageLeaving) return;

            const maxLength =
                addressInput.maxLength > 0

                    ? addressInput.maxLength

                    : 500;

            if (recognizedText.length > maxLength) {

                throw new Error(
                    "Adresa este prea lungă. " +
                    "Vă rugăm să o dictați din nou."
                );
            }

            // Adresa ramane temporar in memorie
            // pana la apasarea butonului Trimite adresa.

            pendingAddress = recognizedText;

            success = true;

            showStatus(
                "Adresa a fost transcrisă. " +
                "Apăsați Trimite adresa pentru confirmare."
            );

        } catch (error) {

            if (error.name !== "AbortError" &&
                !pageLeaving) {

                errorMessage =
                    error.message ||
                    "Serviciul vocal nu este disponibil.";

                showStatus(errorMessage, true);

                console.error(
                    "Eroare transcriere adresă:",
                    error
                );
            }

        } finally {

            transcriptionRequest = null;

            window.librarieAudio?.cancelRecording();

            try {

                if (!pageLeaving) {

                    if (success) {

                        await speak(
                            "Apăsați butonul alăturat, din dreapta, " +
                            "pentru a trimite înregistrarea audio cu adresa."
                        );

                    } else if (errorMessage) {

                        await speak(errorMessage);
                    }
                }

            } finally {

                isProcessing = false;

                updateControls();

                if (success && !pageLeaving) {

                    activeTarget = sendAddressButton;

                    sendAddressButton.focus();

                    activeTarget = null;
                }
            }
        }
    }

    // ==================================================
    // APASAREA MICROFONULUI
    // ==================================================

    microphoneButton.addEventListener(
        "click",
        async function () {

            if (isProcessing || pageLeaving) return;

            cancelReminder(true);

            if (isRecording) {

                stopRecording();

            } else {

                await startRecording();
            }
        }
    );

    // ==================================================
    // TRIMITEREA SI CONFIRMAREA ADRESEI
    // ==================================================

    sendAddressButton.addEventListener(
        "click",
        async function () {

            if (!pendingAddress ||
                isRecording ||
                isProcessing ||
                pageLeaving) {

                return;
            }

            cancelReminder(true);

            isProcessing = true;

            updateControls();

            const confirmedAddress = pendingAddress;

            pendingAddress = "";

            addressInput.value = confirmedAddress;

            addressInput.dispatchEvent(
                new Event("input", {
                    bubbles: true
                })
            );

            addressInput.dispatchEvent(
                new Event("change", {
                    bubbles: true
                })
            );

            showStatus(
                "Adresa a fost trimisă cu succes."
            );

            try {

                await speak(
                    "Adresa a fost trimisă cu succes. " +
                    "Adresa introdusă este: " +
                    confirmedAddress + "."
                );

            } finally {

                isProcessing = false;

                updateControls();
            }
        }
    );

    // ==================================================
    // DEZACTIVAREA MODULUI AUDIO
    // ==================================================

    if (audioToggle) {

        audioToggle.addEventListener(
            "click",
            function () {

                cancelReminder(true);
            }
        );
    }

    // ==================================================
    // OPRIREA AUDIO PRIN ESCAPE
    // ==================================================

    document.addEventListener(
        "keydown",
        function (event) {

            if (event.key === "Escape") {

                cancelReminder(true);

                if (isRecording) {

                    stopRecording();
                }
            }
        }
    );

    // ==================================================
    // PROTECTIA FINALIZARII COMENZII
    // ==================================================

    form.addEventListener(
        "submit",
        function (event) {

            if (isRecording ||
                isProcessing ||
                pendingAddress) {

                event.preventDefault();

                event.stopImmediatePropagation();

                if (pendingAddress &&
                    !isRecording &&
                    !isProcessing) {

                    showStatus(
                        "Confirmați mai întâi adresa dictată.",
                        true
                    );

                    cancelReminder(true);

                    speak(
                        "Apăsați mai întâi butonul Trimite adresa."
                    );
                }

                return;
            }

            cancelReminder(true);

        },
        true
    );

    // ==================================================
    // PARASIREA PAGINII
    // ==================================================

    window.addEventListener(
        "pagehide",
        function () {

            pageLeaving = true;

            cancelReminder(true);

            clearTimeout(recordingTimer);

            stopSilenceDetection();

            window.librarieAudio?.cancelRecording();

            if (mediaRecorder &&
                mediaRecorder.state !== "inactive") {

                mediaRecorder.stop();
            }

            releaseMicrophone();

            if (transcriptionRequest) {

                transcriptionRequest.abort();
            }

            pendingAddress = "";
        }
    );

    updateControls();

});