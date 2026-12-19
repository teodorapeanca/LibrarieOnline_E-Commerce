document.addEventListener("DOMContentLoaded", function () {

    const audioData = document.getElementById("cartAudioData");
    const toggleButton = document.getElementById("audioAccessibilityToggle");
    const checkoutButton = document.getElementById("cartCheckout");
    const clearButton = document.getElementById("cartClear");

    if (!audioData || !toggleButton) {
        return;
    }

    let speaking = false;
    let speechType = "";

    let introductionPlayed = false;
    let guidanceActive = false;
    let checkoutReached = false;
    let guidanceCancelled = false;

    let mouseX = null;
    let mouseY = null;

    let guidanceTimer = null;

    let lastGuidance = "";
    let lastGuidanceTime = 0;

    const repeatInterval = 4000;

    // ==================================================
    // VERIFICAREA MODULUI AUDIO
    // ==================================================

    function isAudioEnabled() {

        return Boolean(
            window.librarieAudio &&
            window.librarieAudio.isEnabled()
        );
    }

    // ==================================================
    // CONTROLUL PRIORITATII GHIDARII
    // ==================================================

    function setGuidanceLock(active) {

        document.body.dataset.cartGuidanceActive =
            String(active);
    }

    function startGuidance() {

        if (!isAudioEnabled() ||
            !checkoutButton ||
            checkoutReached ||
            guidanceCancelled) {

            return;
        }

        guidanceActive = true;

        setGuidanceLock(true);

        lastGuidance = "";
        lastGuidanceTime = 0;

        scheduleGuidance();
    }

    function stopGuidance() {

        guidanceActive = false;

        clearTimeout(guidanceTimer);

        setGuidanceLock(false);
    }

    // ==================================================
    // REDAREA MESAJELOR VOCALE
    // ==================================================

    async function announce(message, type) {

        if (!isAudioEnabled() ||
            speaking ||
            !message) {

            return;
        }

        speaking = true;
        speechType = type;

        try {

            window.librarieAudio.stop();

            await window.librarieAudio.announce(
                message
            );

        } finally {

            speaking = false;
            speechType = "";
        }
    }

    // ==================================================
    // FORMATAREA PRETULUI
    // ==================================================

    function formatPrice(value) {

        const amount = Number(value);

        if (!Number.isFinite(amount)) {
            return "";
        }

        const cents = Math.round(amount * 100);

        const lei = Math.floor(cents / 100);
        const bani = cents % 100;

        let result = lei === 1
            ? "un leu"
            : lei + " lei";

        if (bani > 0) {

            result += bani === 1
                ? " și un ban"
                : " și " + bani + " bani";
        }

        return result;
    }

    // ==================================================
    // ENUMERAREA CARTILOR
    // ==================================================

    function joinTitles(titles) {

        if (titles.length === 0) {
            return "";
        }

        if (titles.length === 1) {
            return titles[0];
        }

        return titles.slice(0, -1).join(", ") +
            " și " +
            titles[titles.length - 1];
    }

    // ==================================================
    // MESAJUL INTRODUCTIV
    // ==================================================

    async function readIntroduction() {

        if (!isAudioEnabled() ||
            introductionPlayed ||
            speaking ||
            !checkoutButton ||
            guidanceCancelled) {

            return;
        }

        const addedBookId =
            audioData.dataset.addedBookId || "";

        const addedBookTitle =
            audioData.dataset.addedBookTitle || "";

        const addedBookQuantity = Number(
            audioData.dataset.addedBookQuantity || 0
        );

        const isPreorder = String(
            audioData.dataset.addedBookIsPreorder
        ).toLowerCase() === "true";

        const books = Array.from(
            document.querySelectorAll(".cart-book")
        );

        if (books.length === 0) {

            setGuidanceLock(false);

            return;
        }

        introductionPlayed = true;

        // Blocam citirea celorlalte elemente
        // inca din timpul mesajului introductiv.

        setGuidanceLock(true);

        let message = "";

        if (addedBookId && addedBookTitle) {

            const otherBooks = books

                .filter(function (book) {

                    return book.dataset.bookId !==
                        addedBookId;
                })

                .map(function (book) {

                    return book.dataset.title;
                })

                .filter(Boolean);

            message =
                "Cartea " +
                addedBookTitle +
                " a fost adăugată cu succes în coș";

            if (isPreorder) {

                message += ", prin precomandă";
            }

            if (otherBooks.length > 0) {

                message +=
                    ", alături de " +
                    joinTitles(otherBooks);
            }

            message += ".";

            if (addedBookQuantity > 1) {

                message +=
                    " Ai acum " +
                    addedBookQuantity +
                    " exemplare din cartea " +
                    addedBookTitle + ".";
            }

        } else {

            message =
                "Te afli în coșul de cumpărături.";
        }

        message +=
            " Valoarea totală a coșului este de " +
            formatPrice(audioData.dataset.cartTotal) +
            ".";

        message +=
            " Te voi ghida către butonul " +
            "Continuă către finalizarea comenzii.";

        if (mouseX === null || mouseY === null) {

            message +=
                " Deplasează cursorul mouse-ului.";
        }

        await announce(
            message,
            "introduction"
        );

        if (!isAudioEnabled() ||
            guidanceCancelled) {

            stopGuidance();

            return;
        }

        startGuidance();

        if (checkoutButton.matches(":hover") ||
            checkoutButton.contains(document.activeElement)) {

            await handleCheckoutArrival();
        }
    }

    // ==================================================
    // CALCULAREA DIRECTIEI CURSORULUI
    // ==================================================

    function getDirection(rect) {

        let horizontal = "";
        let vertical = "";

        if (mouseX < rect.left) {

            horizontal = "mai la dreapta";

        } else if (mouseX > rect.right) {

            horizontal = "mai la stânga";
        }

        if (mouseY < rect.top) {

            vertical = "mai jos";

        } else if (mouseY > rect.bottom) {

            vertical = "mai sus";
        }

        if (horizontal && vertical) {

            return horizontal +
                " și " +
                vertical;
        }

        return horizontal || vertical;
    }

    // ==================================================
    // MESAJUL PENTRU BUTONUL CONTINUA
    // ==================================================

    function getCheckoutMessage() {

        let message =
            "Ai ajuns la butonul Continuă către " +
            "finalizarea comenzii. " +
            "Apasă dacă dorești să continui " +
            "către finalizarea comenzii.";

        if (clearButton && checkoutButton) {

            const checkoutRect =
                checkoutButton.getBoundingClientRect();

            const clearRect =
                clearButton.getBoundingClientRect();

            if (clearRect.top >= checkoutRect.bottom) {

                message +=
                    " Dacă dorești să golești coșul, " +
                    "mută cursorul mai jos.";

            } else if (clearRect.left >= checkoutRect.right) {

                message +=
                    " Dacă dorești să golești coșul, " +
                    "mută cursorul mai la dreapta.";

            } else if (clearRect.right <= checkoutRect.left) {

                message +=
                    " Dacă dorești să golești coșul, " +
                    "mută cursorul mai la stânga.";

            } else {

                message +=
                    " Dacă dorești să golești coșul, " +
                    "caută butonul Golește coșul.";
            }
        }

        return message;
    }

    // ==================================================
    // MESAJUL PENTRU BUTONUL GOLESTE COSUL
    // ==================================================

    function getClearMessage() {

        return "Ai ajuns la butonul Golește coșul. " +
            "Apasă dacă dorești să elimini " +
            "toate cărțile din coș.";
    }

    // ==================================================
    // CONFIGURAREA MESAJELOR AUDIO
    // ==================================================

    function configureButtons() {

        if (checkoutButton) {

            checkoutButton.setAttribute(
                "data-audio",
                getCheckoutMessage()
            );
        }

        if (clearButton) {

            clearButton.setAttribute(
                "data-audio",
                getClearMessage()
            );
        }
    }

    configureButtons();

    setGuidanceLock(
        isAudioEnabled() &&
        Boolean(checkoutButton) &&
        document.querySelector(".cart-book") !== null
    );
    // ==================================================
    // VERIFICAREA POZITIEI CURSORULUI
    // ==================================================

    async function evaluatePosition() {

        if (!isAudioEnabled() ||
            !guidanceActive ||
            guidanceCancelled ||
            checkoutReached ||
            speaking ||
            !checkoutButton) {

            return;
        }

        if (mouseX === null || mouseY === null) {
            return;
        }

        const hoveredElement =
            document.elementFromPoint(
                mouseX,
                mouseY
            );

        if (!hoveredElement) {
            return;
        }

        // Verificam daca utilizatorul a ajuns
        // la butonul de finalizare.

        if (checkoutButton.contains(hoveredElement)) {

            await handleCheckoutArrival();

            return;
        }

        // Butonul de accesibilitate ramane
        // singura exceptie.

        if (toggleButton.contains(hoveredElement)) {

            return;
        }

        // Nu suspendam ghidarea atunci cand
        // cursorul trece peste carti, preturi,
        // cantitati sau butonul Goleste cosul.

        const rect =
            checkoutButton.getBoundingClientRect();

        if (rect.width === 0 ||
            rect.height === 0) {

            return;
        }

        let message = "";

        // Verificam daca destinatia este vizibila.

        if (rect.top >= window.innerHeight) {

            message =
                "Derulează pagina mai jos.";

        } else if (rect.bottom <= 0) {

            message =
                "Derulează pagina mai sus.";

        } else {

            const direction = getDirection(rect);

            if (!direction) {
                return;
            }

            message =
                "Mută cursorul " +
                direction + ".";
        }

        const now = Date.now();

        if (message === lastGuidance &&
            now - lastGuidanceTime < repeatInterval) {

            return;
        }

        lastGuidance = message;
        lastGuidanceTime = now;

        await announce(
            message,
            "guidance"
        );

        lastGuidanceTime = Date.now();

        // Continuam ghidarea indiferent
        // de elementele intalnite pe traseu.

        if (isAudioEnabled() &&
            guidanceActive &&
            !checkoutReached &&
            !guidanceCancelled) {

            scheduleGuidance();
        }
    }

    // ==================================================
    // PROGRAMAREA INDICATIILOR
    // ==================================================

    function scheduleGuidance() {

        clearTimeout(guidanceTimer);

        if (!isAudioEnabled() ||
            !guidanceActive ||
            guidanceCancelled ||
            checkoutReached) {

            return;
        }

        guidanceTimer = setTimeout(
            evaluatePosition,
            350
        );
    }

    // ==================================================
    // URMARIREA CURSORULUI
    // ==================================================

    function updateMousePosition(event) {

        mouseX = event.clientX;
        mouseY = event.clientY;

        if (guidanceActive &&
            !checkoutReached &&
            !guidanceCancelled) {

            scheduleGuidance();
        }
    }

    document.addEventListener(
        "mousemove",
        updateMousePosition
    );

    document.addEventListener(
        "mouseenter",
        updateMousePosition
    );

    document.addEventListener(
        "pointermove",
        updateMousePosition
    );

    // ==================================================
    // SOSIREA LA BUTONUL CONTINUA
    // ==================================================

    async function handleCheckoutArrival() {

        if (!isAudioEnabled() ||
            !guidanceActive ||
            checkoutReached ||
            guidanceCancelled) {

            return;
        }

        checkoutReached = true;
        guidanceActive = false;

        clearTimeout(guidanceTimer);

        lastGuidance = "";
        lastGuidanceTime = 0;

        // Pastram blocarea citirii normale
        // pana la terminarea mesajului de sosire.

        setGuidanceLock(true);

        try {

            if (speaking &&
                speechType === "guidance") {

                window.librarieAudio.stop();
            }

            while (speaking) {

                if (!isAudioEnabled() ||
                    guidanceCancelled) {

                    return;
                }

                await new Promise(function (resolve) {

                    setTimeout(resolve, 50);
                });
            }

            if (!isAudioEnabled() ||
                guidanceCancelled) {

                return;
            }

            configureButtons();

            await announce(
                getCheckoutMessage(),
                "arrival"
            );

        } finally {

            // Dupa sosire, toate elementele
            // isi recapata accesibilitatea normala.

            setGuidanceLock(false);
        }
    }

    if (checkoutButton) {

        checkoutButton.addEventListener(
            "mouseenter",
            handleCheckoutArrival
        );

        checkoutButton.addEventListener(
            "focus",
            handleCheckoutArrival
        );
    }

    // ==================================================
    // BUTONUL DE ACCESIBILITATE AUDIO
    // ==================================================

    toggleButton.addEventListener(
        "mouseenter",

        function () {

            clearTimeout(guidanceTimer);

            if (speaking &&
                speechType === "guidance") {

                window.librarieAudio.stop();
            }
        }
    );

    toggleButton.addEventListener(
        "mouseleave",

        function () {

            scheduleGuidance();
        }
    );

    // ==================================================
    // NAVIGAREA CU TASTATURA
    // ==================================================

    document.addEventListener("focusin", function (event) {

        if (!isAudioEnabled() ||
            !guidanceActive ||
            !(event.target instanceof Element)) {

            return;
        }

        if (checkoutButton &&
            checkoutButton.contains(event.target)) {

            handleCheckoutArrival();

            return;
        }

        if (toggleButton.contains(event.target)) {

            clearTimeout(guidanceTimer);

            if (speaking &&
                speechType === "guidance") {

                window.librarieAudio.stop();
            }

            return;
        }

        // Celelalte elemente nu intrerup
        // ghidarea catre destinatie.

        scheduleGuidance();

    }, true);

    // ==================================================
    // OPRIREA AUDIO LA APASAREA BUTOANELOR
    // ==================================================

    [checkoutButton, clearButton]

        .filter(Boolean)

        .forEach(function (button) {

            button.addEventListener("click", function () {

                guidanceCancelled = true;

                stopGuidance();

                if (window.librarieAudio) {

                    window.librarieAudio.stop();
                }
            });
        });
    // ==================================================
    // DERULAREA PAGINII
    // ==================================================

    window.addEventListener("scroll", function () {

        configureButtons();

        scheduleGuidance();
    });

    window.addEventListener("resize", function () {

        configureButtons();

        scheduleGuidance();
    });

    // ==================================================
    // REPETAREA INDICATIILOR
    // ==================================================

    const guidanceInterval = setInterval(function () {

        if (isAudioEnabled() &&
            guidanceActive &&
            !guidanceCancelled &&
            !checkoutReached &&
            !speaking) {

            evaluatePosition();
        }

    }, 1000);

    // ==================================================
    // CURSORUL PARASESTE FEREASTRA
    // ==================================================

    document.addEventListener("mouseout", function (event) {

        if (!event.relatedTarget) {

            mouseX = null;
            mouseY = null;

            clearTimeout(guidanceTimer);

            if (speaking &&
                speechType === "guidance") {

                window.librarieAudio.stop();
            }
        }
    });

    // ==================================================
    // ACTIVAREA SI DEZACTIVAREA MODULUI AUDIO
    // ==================================================

    toggleButton.addEventListener("click", function () {

        setTimeout(function () {

            if (isAudioEnabled()) {

                guidanceCancelled = false;

                if (!introductionPlayed) {

                    readIntroduction();

                } else if (!checkoutReached) {

                    startGuidance();

                    if (checkoutButton &&
                        checkoutButton.matches(":hover")) {

                        handleCheckoutArrival();
                    }

                } else {

                    setGuidanceLock(false);
                }

            } else {

                guidanceCancelled = true;

                stopGuidance();

                lastGuidance = "";
                lastGuidanceTime = 0;

                if (window.librarieAudio) {

                    window.librarieAudio.stop();
                }
            }

        }, 300);
    });

    // ==================================================
    // OPRIREA PRIN TASTA ESCAPE
    // ==================================================

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {

            guidanceCancelled = true;

            stopGuidance();

            if (window.librarieAudio) {

                window.librarieAudio.stop();
            }
        }
    });

    // ==================================================
    // CURATAREA RESURSELOR
    // ==================================================

    window.addEventListener("pagehide", function () {

        guidanceCancelled = true;

        stopGuidance();

        clearInterval(guidanceInterval);
    });

    // ==================================================
    // CONFIRMAREA VOCALA AUTOMATA
    // ==================================================

    setTimeout(function () {

        readIntroduction();

    }, 700);

});