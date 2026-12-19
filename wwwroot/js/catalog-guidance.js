document.addEventListener("DOMContentLoaded", function () {

    const params = new URLSearchParams(
        window.location.search
    );

    if (params.get("audioGuidance") !== "true") {
        return;
    }

    const bookId = window.location.hash.substring(1);

    if (!bookId.startsWith("carte-")) {
        return;
    }

    const book = document.getElementById(bookId);

    const toggleButton = document.getElementById(
        "audioAccessibilityToggle"
    );

    const backButton = document.querySelector(
        ".inapoi-sus"
    );

    if (!book || !toggleButton) {
        return;
    }

    const card = book.querySelector(".card") || book;

    const titleElement = card.querySelector(".card-title");

    const bookTitle = titleElement
        ? titleElement.textContent.trim()
        : "cartea selectată";

    let guidanceActive = true;
    let speaking = false;
    let insideBook = false;
    let introductionPlayed = false;

    let lastDirection = "";
    let lastAnnouncement = 0;

    let mouseX = null;
    let mouseY = null;

    let guidanceTimer = null;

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
    // REDAREA INSTRUCTIUNILOR VOCALE
    // ==================================================

    async function announce(message) {

        if (!guidanceActive ||
            !isAudioEnabled() ||
            speaking) {

            return;
        }

        speaking = true;

        try {

            window.librarieAudio.stop();

            await window.librarieAudio.announce(
                message
            );

        } finally {

            speaking = false;
        }
    }

    // ==================================================
    // MESAJUL INITIAL
    // ==================================================

    async function introduceGuidance() {

        if (!guidanceActive ||
            !isAudioEnabled() ||
            introductionPlayed) {

            return;
        }

        introductionPlayed = true;

        card.scrollIntoView({

            behavior: "instant",
            block: "center",
            inline: "nearest"
        });

        await announce(

            "Ați ajuns în catalog, la cartea " +

            bookTitle +

            ". Deplasați cursorul mouse-ului. " +

            "Vă voi ghida până la cartea pe care " +

            "ați ales-o."
        );

        evaluatePosition();
    }

    // ==================================================
    // CALCULAREA DIRECTIEI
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

            return horizontal + " și " + vertical;
        }

        return horizontal || vertical;
    }

    // ==================================================
    // VERIFICAREA POZITIEI CURSORULUI
    // ==================================================

    async function evaluatePosition() {

        if (!guidanceActive ||
            !isAudioEnabled() ||
            speaking ||
            mouseX === null ||
            mouseY === null) {

            return;
        }

        const hoveredElement = document.elementFromPoint(
            mouseX,
            mouseY
        );

        // Butonul de revenire ramane disponibil audio.

        if (hoveredElement &&
            hoveredElement.closest(".inapoi-sus")) {

            return;
        }

        const rect = card.getBoundingClientRect();

        const isInside =

            mouseX >= rect.left &&
            mouseX <= rect.right &&
            mouseY >= rect.top &&
            mouseY <= rect.bottom;

        // ==================================================
        // CURSORUL A AJUNS LA CARTE
        // ==================================================

        if (isInside) {

            if (!insideBook) {

                insideBook = true;

                lastDirection = "";
                lastAnnouncement = 0;

                await announce(

                    "Ați ajuns la cartea pe care o căutați. " +

                    bookTitle +

                    ". Acum puteți asculta informațiile " +

                    "despre această carte."
                );

                // Reluam citirea normala a elementului
                // aflat sub cursor.

                if (guidanceActive &&
                    isAudioEnabled()) {

                    const currentElement =
                        document.elementFromPoint(
                            mouseX,
                            mouseY
                        );

                    if (currentElement &&
                        card.contains(currentElement)) {

                        currentElement.dispatchEvent(

                            new MouseEvent("mouseover", {

                                bubbles: true,

                                clientX: mouseX,

                                clientY: mouseY
                            })
                        );
                    }
                }
            }

            return;
        }

        // ==================================================
        // CURSORUL SE AFLA IN AFARA CARTII
        // ==================================================

        if (insideBook) {

            insideBook = false;

            lastDirection = "";
            lastAnnouncement = 0;
        }

        const direction = getDirection(rect);

        if (!direction) {
            return;
        }

        const now = Date.now();

        if (direction === lastDirection &&
            now - lastAnnouncement < repeatInterval) {

            return;
        }

        lastDirection = direction;
        lastAnnouncement = now;

        await announce(

            "Mutați cursorul " + direction + "."
        );

        lastAnnouncement = Date.now();
    }

    // ==================================================
    // URMARIREA CURSORULUI
    // ==================================================

    document.addEventListener("mousemove", function (event) {

        mouseX = event.clientX;
        mouseY = event.clientY;

        if (!guidanceActive ||
            !isAudioEnabled()) {

            return;
        }

        clearTimeout(guidanceTimer);

        guidanceTimer = setTimeout(

            evaluatePosition,

            150
        );
    });

    // Recalculam pozitia si atunci cand pagina
    // este derulata sau redimensionata.

    window.addEventListener("scroll", function () {

        clearTimeout(guidanceTimer);

        guidanceTimer = setTimeout(

            evaluatePosition,

            200
        );
    });

    window.addEventListener("resize", function () {

        clearTimeout(guidanceTimer);

        guidanceTimer = setTimeout(

            evaluatePosition,

            200
        );
    });

    // ==================================================
    // REPETAREA INSTRUCTIUNILOR
    // ==================================================

    const guidanceInterval = setInterval(function () {

        if (guidanceActive &&
            isAudioEnabled() &&
            !insideBook &&
            !speaking) {

            evaluatePosition();
        }

    }, 1000);

    // ==================================================
    // ACCESIBILITATE PRIN TASTATURA
    // ==================================================

    document.addEventListener("keydown", function (event) {

        if (!guidanceActive ||
            !isAudioEnabled()) {

            return;
        }

        if (event.key === "Tab" &&
            !book.contains(document.activeElement) &&
            document.activeElement !== backButton &&
            document.activeElement !== toggleButton) {

            const firstElement = card.querySelector(

                "[data-audio][tabindex='0'], a, button"
            );

            if (firstElement) {

                event.preventDefault();

                insideBook = true;

                firstElement.focus();
            }
        }

        if (event.key === "Escape") {

            clearTimeout(guidanceTimer);

            window.librarieAudio.stop();

            lastAnnouncement = Date.now();
        }
    });

    // ==================================================
    // REVENIREA LA INCEPUTUL CATALOGULUI
    // ==================================================

    if (backButton) {

        backButton.addEventListener("click", function (event) {

            event.preventDefault();

            guidanceActive = false;

            clearTimeout(guidanceTimer);

            clearInterval(guidanceInterval);

            if (window.librarieAudio) {

                window.librarieAudio.stop();
            }

            const catalogUrl = new URL(
                window.location.href
            );

            catalogUrl.searchParams.delete(
                "audioGuidance"
            );

            catalogUrl.hash = "inceput-catalog";

            window.location.assign(
                catalogUrl.toString()
            );
        });
    }

    // ==================================================
    // ACTIVAREA SI DEZACTIVAREA MODULUI AUDIO
    // ==================================================

    toggleButton.addEventListener("click", function () {

        setTimeout(function () {

            if (isAudioEnabled()) {

                introductionPlayed = false;

                insideBook = false;

                lastDirection = "";

                lastAnnouncement = 0;

                introduceGuidance();

            } else {

                clearTimeout(guidanceTimer);

                introductionPlayed = false;

                insideBook = false;

                lastDirection = "";
            }

        }, 300);
    });

    // ==================================================
    // CURATAREA RESURSELOR
    // ==================================================

    window.addEventListener("pagehide", function () {

        guidanceActive = false;

        clearTimeout(guidanceTimer);

        clearInterval(guidanceInterval);
    });

    // ==================================================
    // PORNIREA AUTOMATA A GHIDARII
    // ==================================================

    setTimeout(function () {

        introduceGuidance();

    }, 700);

});