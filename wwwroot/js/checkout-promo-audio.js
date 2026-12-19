document.addEventListener("DOMContentLoaded", function () {

    const offersSection =
        document.getElementById("checkoutOffersSection");

    const addressInput =
        document.getElementById("DeliveryAddress");

    const audioToggle =
        document.getElementById("audioAccessibilityToggle");

    if (!offersSection) return;

    let activeTarget = null;

    // ==========================================
    // VERIFICAREA MODULUI AUDIO
    // ==========================================

    function isAudioEnabled() {

        return window.librarieAudio?.isEnabled() === true;
    }

    // ==========================================
    // IDENTIFICAREA CELEI MAI AVANTAJOASE OFERTE
    // ==========================================

    function getBestOffer() {

        const offers = Array.from(
            offersSection.querySelectorAll(".checkout-offer")
        );

        return offers.filter(function (offer) {

            if (offer.dataset.offerEligible !== "true") {

                return false;
            }

            return offer.dataset.offerRequiresCode !== "true" ||
                offer.querySelector(".use-promo-code:not(:disabled)");

        }).sort(function (first, second) {

            return Number(second.dataset.offerSaving || 0) -
                Number(first.dataset.offerSaving || 0);

        })[0] || null;
    }

    // ==========================================
    // FORMATAREA VOCALA A SUMELOR
    // ==========================================

    function formatSaving(value) {

        const totalBani = Math.round(
            Number(value || 0) * 100
        );

        const lei = Math.floor(totalBani / 100);

        const bani = totalBani % 100;

        let parts = [];

        if (lei > 0) {

            parts.push(
                lei === 1
                    ? "un leu"
                    : lei + (
                        lei % 100 >= 20 ||
                            lei % 100 === 0
                            ? " de lei"
                            : " lei"
                    )
            );
        }

        if (bani > 0) {

            parts.push(
                bani === 1
                    ? "un ban"
                    : bani + (
                        bani >= 20
                            ? " de bani"
                            : " bani"
                    )
            );
        }

        return parts.length > 0
            ? parts.join(" și ")
            : "zero lei";
    }

    // ==========================================
    // PRONUNTAREA CODURILOR PROMOTIONALE
    // ==========================================

    function pronounceCode(code) {

        const numbers = {

            "0": "zero",
            "1": "unu",
            "2": "doi",
            "3": "trei",
            "4": "patru",
            "5": "cinci",
            "6": "șase",
            "7": "șapte",
            "8": "opt",
            "9": "nouă",
            "10": "zece",
            "11": "unsprezece",
            "12": "doisprezece",
            "13": "treisprezece",
            "14": "paisprezece",
            "15": "cincisprezece",
            "16": "șaisprezece",
            "17": "șaptesprezece",
            "18": "optsprezece",
            "19": "nouăsprezece",
            "20": "douăzeci",
            "30": "treizeci",
            "40": "patruzeci",
            "50": "cincizeci",
            "60": "șaizeci",
            "70": "șaptezeci",
            "80": "optzeci",
            "90": "nouăzeci",
            "100": "o sută"
        };

        return String(code)

            .replace(/SARBATORI/gi, "Sărbători")

            .replace(/CRACIUN/gi, "Crăciun")

            .replace(/REDUCERE/gi, "Reducere")

            .replace(/CARTE/gi, "Carte")

            .replace(/CARTI/gi, "Cărți")

            .replace(/-/g, " cratimă ")

            .replace(/_/g, " liniuță jos ")

            .replace(/\d+/g, function (number) {

                if (numbers[number]) {

                    return " " + numbers[number] + " ";
                }

                const value = Number(number);

                if (value > 20 &&
                    value < 100 &&
                    !number.startsWith("0")) {

                    const tens =
                        Math.floor(value / 10) * 10;

                    const units = value % 10;

                    return " " +
                        numbers[String(tens)] +
                        " și " +
                        numbers[String(units)] +
                        " ";
                }

                return " " +
                    number.split("").map(function (digit) {

                        return numbers[digit];

                    }).join(" ") +
                    " ";
            })

            .replace(/\s+/g, " ")

            .trim();
    }

    // ==========================================
    // CONSTRUIREA MESAJULUI VOCAL AL OFERTEI
    // ==========================================

    function getOfferMessage(offer) {

        if (!offer) {

            return "Momentan nu există nicio ofertă disponibilă " +
                "pentru comanda dumneavoastră.";
        }

        if (offer.dataset.offerEligible !== "true") {

            return "Condițiile acestei oferte nu sunt îndeplinite.";
        }

        const percentage = Number(
            offer.dataset.offerPercentage || 0
        ).toLocaleString("ro-RO");

        const savingText = formatSaving(
            offer.dataset.offerSaving
        );

        const bestOffer = getBestOffer();

        let message = offer === bestOffer

            ? "Oferta cea mai avantajoasă pentru dumneavoastră " +
            "este o reducere de "

            : "Această ofertă vă oferă o reducere de ";

        message += percentage + " la sută. ";

        message +=
            "Economia dumneavoastră va fi de " +
            savingText + ". ";

        if (offer.dataset.offerRequiresCode === "true") {

            const buttons = Array.from(
                offer.querySelectorAll(
                    ".use-promo-code:not(:disabled)"
                )
            );

            const codes = buttons.map(function (button) {

                return button.dataset.code || "";

            }).filter(Boolean);

            const spokenCodes = codes.map(function (code) {

                return pronounceCode(code);
            });

            if (spokenCodes.length === 1) {

                message +=
                    "Codul promoțional este " +
                    spokenCodes[0] + ". ";

                message +=
                    "Apăsați butonul Folosește codul, din dreapta jos.";

            } else if (spokenCodes.length > 1) {

                message +=
                    "Codurile promoționale disponibile sunt " +
                    spokenCodes.join(", ") + ". ";

                message +=
                    "Apăsați butonul Folosește codul, " +
                    "din dreptul codului dorit.";

            } else {

                message +=
                    "Momentan nu există un cod promoțional disponibil.";
            }

        } else {

            message +=
                "Nu este necesar un cod promoțional. " +
                "Reducerea se aplică automat dacă este " +
                "cea mai avantajoasă ofertă eligibilă.";
        }

        return message;
    }
    // ==========================================
    // CITIREA MESAJULUI O SINGURA DATA
    // ==========================================

    function configureAudio(element, getMessage) {

        if (!element) return;

        async function readMessage(event) {

            if (!isAudioEnabled() ||
                addressInput?.readOnly ||
                element.disabled ||
                activeTarget === element) {

                return;
            }

            // Butonul Foloseste codul are prioritate
            // fata de mesajul general al ofertei.

            const promoButton =
                event.target.closest(".use-promo-code");

            if (promoButton && promoButton !== element) {

                return;
            }

            if (activeTarget) {

                window.librarieAudio?.stop();
            }

            activeTarget = element;

            await window.librarieAudio?.announce(
                getMessage()
            );
        }

        function stopMessage() {

            if (activeTarget === element) {

                activeTarget = null;

                window.librarieAudio?.stop();
            }
        }

        element.addEventListener(
            "mouseenter",
            readMessage
        );

        element.addEventListener(
            "mouseleave",
            stopMessage
        );

        element.addEventListener(
            "focusin",
            readMessage
        );

        element.addEventListener(
            "focusout",
            function (event) {

                if (!element.contains(event.relatedTarget)) {

                    stopMessage();
                }
            }
        );
    }

    // ==========================================
    // TITLUL SECTIUNII
    // ==========================================

    const title =
        offersSection.querySelector("h5.card-title");

    if (title) {

        title.setAttribute("tabindex", "0");

        configureAudio(
            title,
            function () {

                return getOfferMessage(getBestOffer());
            }
        );
    }

    // ==========================================
    // CASETELE OFERTELOR
    // ==========================================

    const offers =
        offersSection.querySelectorAll(".checkout-offer");

    offers.forEach(function (offer) {

        configureAudio(
            offer,
            function () {

                return getOfferMessage(offer);
            }
        );
    });

    // ==========================================
    // SITUATIA IN CARE NU EXISTA OFERTE
    // ==========================================

    const noOffer =
        offersSection.querySelector(".alert");

    if (noOffer) {

        noOffer.setAttribute("tabindex", "0");

        configureAudio(
            noOffer,
            function () {

                return getOfferMessage(null);
            }
        );
    }

    // ==========================================
    // BUTONUL FOLOSESTE CODUL
    // ==========================================

    offersSection.querySelectorAll(".use-promo-code")
        .forEach(function (button) {

            configureAudio(
                button,
                function () {

                    return "Apăsați butonul Folosește codul " +
                        "pentru a aplica reducerea " +
                        "la comanda dumneavoastră.";
                }
            );

            button.addEventListener("click", function () {

                if (activeTarget) {

                    activeTarget = null;

                    window.librarieAudio?.stop();
                }
            });
        });
    // ==========================================
    // CONFIRMAREA VOCALA A CODULUI PROMOTIONAL
    // ==========================================

    const promoInput =
        document.getElementById("PromoCode");

    const promoFeedback =
        document.getElementById("promoFeedback");

    const discountValue =
        document.getElementById("discountValue");

    const appliedDiscountInfo =
        document.getElementById("appliedDiscountInfo");

    let lastConfirmation = "";

    if (promoInput && promoFeedback) {

        const observer = new MutationObserver(function () {

            const feedback =
                promoFeedback.textContent.trim();

            const code = promoInput.value.trim();

            if (!code ||
                feedback.startsWith("Se verifică")) {

                lastConfirmation = "";

                return;
            }

            if (!isAudioEnabled() ||
                addressInput?.readOnly ||
                !feedback) {

                return;
            }

            const confirmationKey =
                code + "|" + feedback;

            if (lastConfirmation === confirmationKey) {

                return;
            }

            let message = "";

            if (promoFeedback.classList.contains("text-success") &&
                feedback.startsWith("Reducere aplicată:")) {

                const discountInfo =
                    appliedDiscountInfo?.textContent || "";

                const percentageMatch =
                    discountInfo.match(/\(([\d.,]+)\s*%\)/);

                const percentage = percentageMatch
                    ? percentageMatch[1].replace(".", ",")
                    : "";

                const saving = Math.abs(
                    parseFloat(
                        (discountValue?.textContent || "0")
                            .replace("RON", "")
                            .trim()
                            .replace(",", ".")
                    )
                );

                message =
                    "Codul promoțional a fost introdus cu succes. ";

                if (percentage) {

                    message +=
                        "Se aplică o reducere de " +
                        percentage + " la sută. ";
                }

                if (Number.isFinite(saving) && saving > 0) {

                    message +=
                        "Economia dumneavoastră va fi de " +
                        formatSaving(saving) + ".";
                }

            } else if (
                promoFeedback.classList.contains("text-danger") &&
                feedback.includes("nu este valid")
            ) {

                message =
                    "Codul promoțional introdus nu este valid " +
                    "pentru această comandă.";
            }

            if (message) {

                lastConfirmation = confirmationKey;

                activeTarget = null;

                window.librarieAudio?.stop();

                window.librarieAudio?.announce(message);
            }
        });

        observer.observe(promoFeedback, {

            childList: true,
            characterData: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["class"]
        });
    }
    // ==========================================
    // DEZACTIVAREA MODULUI AUDIO
    // ==========================================

    if (audioToggle) {

        audioToggle.addEventListener("click", function () {

            if (activeTarget) {

                activeTarget = null;

                window.librarieAudio?.stop();
            }
        });
    }

    // ==========================================
    // OPRIREA MESAJULUI PRIN ESCAPE
    // ==========================================

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape" && activeTarget) {

            activeTarget = null;

            window.librarieAudio?.stop();
        }
    });

});