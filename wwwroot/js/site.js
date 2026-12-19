document.addEventListener("DOMContentLoaded", function () {

    const toggleButton = document.getElementById(
        "audioAccessibilityToggle"
    );

    const securityToken = document.querySelector(
        "#audioSecurityToken input[name='__RequestVerificationToken']"
    );

    if (!toggleButton || !securityToken) {
        return;
    }

    const isVirtualFriendPage =
        document.getElementById("microphoneButton") !== null;

    const isCheckoutPage =
        document.getElementById("checkoutForm") !== null;

    // Identificarea cartii recomandate.

    const guidanceParams = new URLSearchParams(
        window.location.search
    );

    const guidanceBookId =
        window.location.hash.substring(1);

    const guidanceBook =
        guidanceParams.get("audioGuidance") === "true" &&
            guidanceBookId.startsWith("carte-")
            ? document.getElementById(guidanceBookId)
            : null;

    let audioEnabled =
        sessionStorage.getItem("audioAccessibility") === "true";

    let speechTimer = null;
    let currentAudio = null;
    let currentAudioUrl = null;
    let currentRequest = null;

    let automaticReading = false;
    let microphoneActive = false;
    let priorityReading = false;

    const pronunciationDictionary = [
        {
            pattern: /\bonline\b/giu,
            replacement: "onlain"
        },
        {
            pattern: /\bon-line\b/giu,
            replacement: "onlain"
        },
        {
            pattern: /\blogout\b/giu,
            replacement: "Deconectare de la cont"
        },
        {
            pattern: /\blogot\b/giu,
            replacement: "Deconectare de la cont"
        },
        {
            pattern: /Evgheni\s+Oneghin/giu,
            replacement: "Evghení, Oneghin"
        },
        {
            pattern: /coperta\s+cărții\s*:?\s*/giu,
            replacement: "Cartea "
        }
    ];

    const units = [
        "zero", "unu", "doi", "trei", "patru",
        "cinci", "șase", "șapte", "opt", "nouă"
    ];

    const teens = [
        "zece", "unsprezece", "doisprezece",
        "treisprezece", "paisprezece",
        "cincisprezece", "șaisprezece",
        "șaptesprezece", "optsprezece",
        "nouăsprezece"
    ];

    const tens = [
        "", "", "douăzeci", "treizeci",
        "patruzeci", "cincizeci", "șaizeci",
        "șaptezeci", "optzeci", "nouăzeci"
    ];

    function numberToRomanian(number) {

        if (!Number.isSafeInteger(number) ||
            number < 0 ||
            number > 999999) {

            return String(number);
        }

        if (number < 10) {
            return units[number];
        }

        if (number < 20) {
            return teens[number - 10];
        }

        if (number < 100) {

            const ten = Math.floor(number / 10);
            const remainder = number % 10;

            return tens[ten] +
                (remainder
                    ? " și " + units[remainder]
                    : "");
        }

        if (number < 1000) {

            const hundred = Math.floor(number / 100);
            const remainder = number % 100;

            let result;

            if (hundred === 1) {

                result = "o sută";

            } else if (hundred === 2) {

                result = "două sute";

            } else {

                result = units[hundred] + " sute";
            }

            if (remainder) {

                result += " " +
                    numberToRomanian(remainder);
            }

            return result;
        }

        const thousands = Math.floor(number / 1000);
        const remainder = number % 1000;

        let result;

        if (thousands === 1) {

            result = "o mie";

        } else {

            let thousandsText =
                numberToRomanian(thousands);

            if (thousands === 2) {

                thousandsText = "două";

            } else {

                thousandsText = thousandsText
                    .replace(/doi$/, "două")
                    .replace(/unu$/, "una");
            }

            result = thousandsText +
                (thousands >= 20
                    ? " de mii"
                    : " mii");
        }

        if (remainder) {

            result += " " +
                numberToRomanian(remainder);
        }

        return result;
    }

    function cleanText(text) {

        return (text || "")
            .replace(/\p{Extended_Pictographic}/gu, "")
            .replace(/\s+/g, " ")
            .trim();
    }

    function getSpeechLengthScale(text, element = null) {

        const value = cleanText(text);

        if (/^autor[.!]?$/iu.test(value)) {
            return 1.50;
        }

        if (element &&
            element.closest(".ai-message-content")) {

            return 1.0;
        }

        if (/^(prețul|cantitatea|totalul|valoarea totală|ai comandat)/iu
            .test(value)) {

            return 1.0;
        }

        if (element && element.matches(
            ".recommendation-description, " +
            "#detailsBookDescription"
        )) {

            return 1.15;
        }

        if (/^descrierea cărții/iu.test(value)) {

            return 1.15;
        }

        const difficultNames = [

            /Evgh[eé]ni\s+On[eé]ghin/iu

        ];

        if (difficultNames.some(
            pattern => pattern.test(value)
        )) {

            return 1.60;
        }

        if (element && element.matches(
            ".book-title, " +
            ".book-author, " +
            ".card-title, " +
            ".recommendation-title, " +
            ".recommendation-author, " +
            ".order-book-title, " +
            "#bookTitle, " +
            "#bookAuthor, " +
            "#detailsBookTitle"
        )) {

            return 1.30;
        }

        if (/^(titlul cărții|autorul cărții|coperta cărții|cartea)/iu
            .test(value)) {

            return 1.30;
        }

        return 1.0;
    }
    function prepareSpeechText(text) {

        let result = cleanText(text);

        if (/^autor[.!]?$/iu.test(result)) {

            result = "Numele autorului.";
        }

        if (!result) {
            return "";
        }

        if (/^coș[.!]?$/iu.test(result)) {

            result = "Coșul de cumpărături.";
        }

        if (/^acasă[.!]?$/iu.test(result)) {

            result = "Pagina de acasă.";
        }

        if (/^(logout|logot|log out)[.!]?$/iu.test(result)) {

            result = "Deconectare de la cont.";
        }

        pronunciationDictionary.forEach(function (item) {

            result = result.replace(
                item.pattern,
                item.replacement
            );
        });

        const containsIdentifier =
            /\bISBN\b|cod\s+promoțional|cod\s+promo|codul\s+promoțional/iu
                .test(result);

        if (!containsIdentifier) {

            result = result.replace(
                /(?<![\p{L}\p{N}.,])(\d{1,6})(?:[.,](\d{1,2}))?\s*(?:RON|lei|leu)\b/giu,

                function (match, whole, decimal) {

                    const lei = Number(whole);

                    const bani = decimal
                        ? Number(decimal.padEnd(2, "0"))
                        : 0;

                    let priceText =
                        lei === 1

                            ? "un leu"

                            : numberToRomanian(lei) +
                            (lei >= 20 &&
                                (lei % 100 === 0 ||
                                    lei % 100 >= 20)
                                ? " de lei"
                                : " lei");

                    if (bani > 0) {

                        priceText += " și " +

                            (bani === 1

                                ? "un ban"

                                : numberToRomanian(bani) +
                                (bani >= 20
                                    ? " de bani"
                                    : " bani"));
                    }

                    return priceText;
                }
            );

            result = result.replace(
                /(?<![\p{L}\p{N}_.,:/-])\d{1,6}(?![\p{L}\p{N}_:/-]|[.,]\d)/gu,

                function (match) {

                    if (match.length > 1 &&
                        match.startsWith("0")) {

                        return match;
                    }

                    return numberToRomanian(
                        Number(match)
                    );
                }
            );
        }

        return result;
    }

    function releaseAudio() {

        if (currentAudio) {

            currentAudio.pause();
            currentAudio = null;
        }

        if (currentAudioUrl) {

            URL.revokeObjectURL(currentAudioUrl);
            currentAudioUrl = null;
        }
    }

    function stopSpeaking() {

        clearTimeout(speechTimer);
        speechTimer = null;

        automaticReading = false;

        if (currentRequest) {

            currentRequest.abort();
            currentRequest = null;
        }

        releaseAudio();
    }

    function splitText(text, maxLength = 1000) {

        const chunks = [];

        let remaining = cleanText(text);

        while (remaining.length > maxLength) {

            const candidate = remaining.substring(
                0,
                maxLength
            );

            let splitPosition = Math.max(
                candidate.lastIndexOf(". "),
                candidate.lastIndexOf("! "),
                candidate.lastIndexOf("? "),
                candidate.lastIndexOf("; ")
            );

            if (splitPosition >= maxLength / 2) {

                splitPosition++;

            } else {

                splitPosition =
                    candidate.lastIndexOf(" ");
            }

            if (splitPosition <= 0) {

                splitPosition = maxLength;
            }

            const chunk = remaining
                .substring(0, splitPosition)
                .trim();

            if (chunk) {

                chunks.push(chunk);
            }

            remaining = remaining
                .substring(splitPosition)
                .trim();
        }

        if (remaining) {

            chunks.push(remaining);
        }

        return chunks;
    }

    async function requestAudio(
        text,
        request,
        lengthScale = 1.0
    ) {

        const response = await fetch("/Audio/Speak", {

            method: "POST",

            credentials: "same-origin",

            headers: {

                "Content-Type": "application/json",

                "RequestVerificationToken":
                    securityToken.value
            },

            body: JSON.stringify({

                text: text,
                lengthScale: lengthScale
            }),

            signal: request.signal
        });

        if (!response.ok || response.redirected) {

            throw new Error(
                "Serviciul audio nu este disponibil."
            );
        }

        const audioBlob = await response.blob();

        if (!audioBlob.type.startsWith("audio/")) {

            throw new Error(
                "Raspuns audio invalid."
            );
        }

        return audioBlob;
    }

    function playAudio(audioBlob, request) {

        return new Promise(function (resolve, reject) {

            if (request.signal.aborted ||
                currentRequest !== request) {

                resolve();
                return;
            }

            releaseAudio();

            currentAudioUrl =
                URL.createObjectURL(audioBlob);

            const audio = new Audio(currentAudioUrl);

            currentAudio = audio;

            audio.volume = 1;

            let finished = false;

            function finish(error) {

                if (finished) return;

                finished = true;

                audio.removeEventListener(
                    "ended",
                    onEnded
                );

                audio.removeEventListener(
                    "error",
                    onError
                );

                request.signal.removeEventListener(
                    "abort",
                    onAbort
                );

                if (currentAudio === audio) {

                    releaseAudio();
                }

                if (error) {

                    reject(error);

                } else {

                    resolve();
                }
            }

            function onEnded() {

                finish();
            }

            function onError() {

                finish(
                    new Error("Redarea audio a esuat.")
                );
            }

            function onAbort() {

                audio.pause();

                finish();
            }

            audio.addEventListener(
                "ended",
                onEnded
            );

            audio.addEventListener(
                "error",
                onError
            );

            request.signal.addEventListener(
                "abort",
                onAbort,
                { once: true }
            );

            audio.play().catch(function (error) {

                finish(error);
            });
        });
    }
    // ==================================================
    // REDAREA AUDIO
    // ==================================================

    async function speak(
        text,
        isAutomatic = false,
        lengthScale = 1.0,
        isPriority = false,
        isToggleSpeech = false
    ) {

        text = prepareSpeechText(text);

        if ((!audioEnabled && !isToggleSpeech) ||
            !text) {

            return false;
        }

        if ((microphoneActive || priorityReading) &&
            !isPriority) {

            return false;
        }

        // Suspendam citirea normala in timpul
        // ghidarii catre butonul de finalizare.

        if (document.body.dataset.cartGuidanceActive === "true" &&
            !isPriority &&
            !isToggleSpeech) {

            return false;
        }

        stopSpeaking();

        automaticReading = isAutomatic;

        const request = new AbortController();

        currentRequest = request;

        const chunks = splitText(text);

        try {

            for (const chunk of chunks) {

                if ((!audioEnabled && !isToggleSpeech) ||
                    request.signal.aborted ||
                    currentRequest !== request) {

                    return false;
                }

                const audioBlob = await requestAudio(
                    chunk,
                    request,
                    lengthScale
                );

                if ((!audioEnabled && !isToggleSpeech) ||
                    request.signal.aborted ||
                    currentRequest !== request) {

                    return false;
                }

                await playAudio(
                    audioBlob,
                    request
                );
            }

            return !request.signal.aborted;

        } catch (error) {

            if (error.name !== "AbortError" &&
                !request.signal.aborted) {

                console.error(
                    "Eroare audio:",
                    error
                );
            }

            return false;

        } finally {

            if (currentRequest === request) {

                stopSpeaking();
            }
        }
    }

    // ==================================================
    // COORDONAREA CU MICROFONUL WHISPER
    // ==================================================

    async function announce(text) {

        priorityReading = true;

        try {

            return await speak(
                text,
                true,
                1.0,
                true
            );

        } finally {

            priorityReading = false;
        }
    }

    window.librarieAudio = {

        isEnabled: function () {

            return audioEnabled;
        },

        stop: function () {

            stopSpeaking();
        },

        beginRecording: function () {

            microphoneActive = true;

            stopSpeaking();

            // Nu redam niciun mesaj vocal
            // in timpul inregistrarii.
        },

        finishRecording: async function (success) {

            microphoneActive = true;

            stopSpeaking();

            try {

                if (success && audioEnabled) {

                    await announce(
                        "Acum poți apăsa butonul alăturat, din dreapta, " +
                        "pentru a trimite mesajul vocal prietenului tău virtual."
                    );
                }

            } finally {

                microphoneActive = false;
            }
        },

        cancelRecording: function () {

            stopSpeaking();

            microphoneActive = false;
        },

        announce: async function (text) {

            return await announce(text);
        },

        replayResponse: async function () {

            const messages = document.querySelectorAll(
                ".ai-assistant-message .ai-message-content"
            );

            const lastMessage =
                messages[messages.length - 1];

            if (lastMessage) {

                await announce(
                    lastMessage.textContent
                );
            }
        }
    };

    // ==================================================
    // BUTONUL PENTRU ACCESIBILITATE AUDIO
    // ==================================================

    function getToggleMessage() {

        return audioEnabled

            ? "Dezactivează funcția de accesibilitate audio."

            : "Activează funcția de accesibilitate audio.";
    }

    function updateButton() {

        toggleButton.classList.toggle(
            "btn-primary",
            audioEnabled
        );

        toggleButton.classList.toggle(
            "btn-outline-primary",
            !audioEnabled
        );

        toggleButton.setAttribute(
            "aria-pressed",
            String(audioEnabled)
        );

        const label = getToggleMessage();

        toggleButton.setAttribute(
            "aria-label",
            label
        );

        toggleButton.title = label;
    }

    // ==================================================
    // CITIREA BUTONULUI CHIAR DACA MODUL AUDIO ESTE OPRIT
    // ==================================================

    let toggleSpeechTimer = null;

    function cancelToggleSpeechTimer() {

        clearTimeout(toggleSpeechTimer);

        toggleSpeechTimer = null;
    }

    function readToggleButton() {

        cancelToggleSpeechTimer();

        if (microphoneActive ||
            priorityReading ||
            automaticReading) {

            return;
        }

        toggleSpeechTimer = setTimeout(function () {

            toggleSpeechTimer = null;

            if (microphoneActive ||
                priorityReading ||
                automaticReading) {

                return;
            }

            speak(
                getToggleMessage(),
                false,
                1.0,
                false,
                true
            );

        }, 250);
    }

    // Citirea la trecerea cursorului peste buton.

    toggleButton.addEventListener(
        "mouseenter",
        readToggleButton
    );

    toggleButton.addEventListener(
        "mouseleave",
        cancelToggleSpeechTimer
    );

    // Citirea la navigarea cu tastatura.

    toggleButton.addEventListener(
        "focus",
        readToggleButton
    );

    toggleButton.addEventListener(
        "blur",
        cancelToggleSpeechTimer
    );

    // Activarea sau dezactivarea modulului audio.

    toggleButton.addEventListener("click", function () {

        cancelToggleSpeechTimer();

        stopSpeaking();

        audioEnabled = !audioEnabled;

        sessionStorage.setItem(
            "audioAccessibility",
            String(audioEnabled)
        );

        updateButton();

        if (audioEnabled) {

            if (!microphoneActive &&
                !isVirtualFriendPage &&
                !isCheckoutPage &&
                !guidanceBook &&
                !document.getElementById("cartAudioData")) {

                speak(
                    "Modul de accesibilitate audio a fost activat."
                );
            }

        } else {

            stopSpeaking();

            sessionStorage.removeItem(
                "virtualFriendAudioPending"
            );

            sessionStorage.removeItem(
                "virtualFriendVoiceSent"
            );
        }
    });
    // ==================================================
    // IDENTIFICAREA TEXTULUI CARE TREBUIE CITIT
    // ==================================================

    function getElementText(element) {

        if (element.id === "replayResponseButton") {

            return "Apasă acest buton pentru a asculta din nou ultimul răspuns al prietenului tău virtual.";
        }

        const visibleText = cleanText(
            element.innerText ||
            element.getAttribute("value") ||
            ""
        );

        if (element.closest(".navbar") &&
            /^coș(?:\s*\(\d+\))?$/iu.test(visibleText)) {

            return "Coșul de cumpărături.";
        }

        if (/^(logout|logot|log out)$/iu.test(visibleText)) {

            return "Deconectare de la cont.";
        }

        if (/^vezi tot(?:\s*\(\d+\))?$/iu.test(visibleText)) {

            const href =
                element.getAttribute("href") || "";

            if (/BookRatings/i.test(href)) {

                return "Vezi toate cărțile cărora " +
                    "le poți acorda calificative.";
            }
        }

        if (element.id === "microphoneButton") {

            return "Apasă acest buton pentru a-i comunica " +
                "prietenului tău virtual ce cărți dorești să cumperi.";
        }

        const text =
            element.getAttribute("data-audio") ||
            element.getAttribute("aria-label") ||
            element.innerText ||
            element.getAttribute("title") ||
            element.getAttribute("value") ||
            "";

        return cleanText(text);
    }

    const audioSelector =
        "a, button, input[type='submit'], " +
        "input[type='button'], [data-audio]";

    // ==================================================
    // ELEMENTELE CARE POT FI CITITE
    // ==================================================

    function canReadElement(element) {

        // ==================================================
        // MODUL SPECIAL DE GHIDARE IN COS
        // ==================================================

        // In timpul ghidarii catre butonul de finalizare
        // suspendam citirea normala a tuturor elementelor.

        if (document.body.dataset.cartGuidanceActive === "true") {

            return false;
        }

        if (isCheckoutPage) {

            return false;
        }

        if (!element ||
            element === toggleButton ||
            element.disabled) {

            return false;
        }

        // ==================================================
        // MODUL SPECIAL DE GHIDARE IN CATALOG
        // ==================================================

        if (guidanceBook &&
            guidanceParams.get("audioGuidance") === "true") {

            // Citim exclusiv cartea recomandata
            // si butonul de revenire la inceputul catalogului.

            if (!guidanceBook.contains(element) &&
                !element.closest(".inapoi-sus")) {

                return false;
            }
        }

        // ==================================================
        // PRIETENUL VIRTUAL
        // ==================================================

        if (isVirtualFriendPage) {

            if (element.id === "replayResponseButton") {

                return true;
            }

            if (element.id === "microphoneButton") {

                return !microphoneActive &&
                    element.getAttribute("aria-pressed") !== "true";
            }

            return Boolean(
                element.closest("main .card.h-100")
            );
        }

        // Pe celelalte pagini pastram
        // comportamentul audio anterior.

        return !element.closest(
            "[data-audio-ignore='true']"
        );
    }

    // ==================================================
    // CITIREA LA TRECEREA MOUSE-ULUI
    // ==================================================

    document.addEventListener("mouseover", function (event) {

        if (!audioEnabled ||
            automaticReading ||
            priorityReading ||
            microphoneActive) {

            return;
        }

        if (!(event.target instanceof Element)) {

            return;
        }

        const element = event.target.closest(
            audioSelector
        );

        if (!canReadElement(element)) {

            return;
        }

        if (element.contains(event.relatedTarget)) {

            return;
        }

        const text = getElementText(element);

        if (!text) {

            return;
        }

        stopSpeaking();

        const lengthScale = getSpeechLengthScale(
            text,
            element
        );

        speechTimer = setTimeout(function () {

            if (audioEnabled &&
                !automaticReading &&
                !priorityReading &&
                !microphoneActive &&
                canReadElement(element)) {

                speak(
                    text,
                    false,
                    lengthScale
                );
            }

        }, 250);
    });

    document.addEventListener("mouseout", function (event) {

        if (microphoneActive ||
            priorityReading ||
            automaticReading) {

            return;
        }

        if (!(event.target instanceof Element)) {

            return;
        }

        const element = event.target.closest(
            audioSelector
        );

        if (element &&
            !element.contains(event.relatedTarget)) {

            clearTimeout(speechTimer);
        }
    });
    // ==================================================
    // ACCESIBILITATE PRIN TASTATURA
    // ==================================================

    document.addEventListener("focusin", function (event) {

        if (!audioEnabled ||
            microphoneActive ||
            priorityReading ||
            (isVirtualFriendPage && automaticReading)) {

            return;
        }

        if (!(event.target instanceof Element)) {

            return;
        }

        const element = event.target.closest(
            audioSelector
        );

        if (!canReadElement(element)) {

            return;
        }

        const text = getElementText(element);

        const lengthScale = getSpeechLengthScale(
            text,
            element
        );

        speak(
            text,
            false,
            lengthScale
        );
    });

    // ==================================================
    // OPRIREA REDARII AUDIO
    // ==================================================

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {

            cancelToggleSpeechTimer();

            stopSpeaking();
        }
    });

    window.addEventListener(

        "pagehide",

        function () {

            cancelToggleSpeechTimer();

            stopSpeaking();
        }
    );

    // ==================================================
    // CITIREA AUTOMATA A RASPUNSURILOR AI
    // ==================================================

    async function readVirtualFriendResponse() {

        if (!audioEnabled ||
            microphoneActive ||
            priorityReading) {

            return;
        }

        const response = document.querySelector(
            "[data-audio-autoplay='true']"
        );

        const voiceSent =
            sessionStorage.getItem(
                "virtualFriendVoiceSent"
            ) === "true";

        sessionStorage.removeItem(
            "virtualFriendVoiceSent"
        );

        if (!response) {

            return;
        }

        response.removeAttribute(
            "data-audio-autoplay"
        );

        const text = getElementText(response);

        priorityReading = true;

        try {

            if (voiceSent) {

                await speak(
                    "Înregistrarea a fost trimisă cu succes.",
                    true,
                    1.0,
                    true
                );
            }

            if (text && audioEnabled) {

                await speak(
                    text,
                    true,
                    1.0,
                    true
                );
            }

        } finally {

            priorityReading = false;
        }
    }

    updateButton();

    speechTimer = setTimeout(function () {

        readVirtualFriendResponse();

    }, 350);

});