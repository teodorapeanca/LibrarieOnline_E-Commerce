using System;
using System.Collections.Generic;
using LibrarieOnline.Models;

namespace LibrarieOnline.Services
{
    public static class BookImageHelper
    {
        private static readonly Dictionary<string, string> ImageMap =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Ion"] = "ion.jpg",
                ["Morometii"] = "Morometii.jpg",
                ["Moromeții"] = "Morometii.jpg",
                ["Enigma Otiliei"] = "enigmaOtiliei.jpg",
                ["Patul lui Procust"] = "patulluiprocust.jpg",
                ["Amintiri din copilărie"] = "amintiridincopilarie.jpg",
                ["Orbitor"] = "orbitor.jpg",
                ["Marile speranțe"] = "marilesperante.jpg",
                ["Jane Eyre"] = "janeeyre.jpg",
                ["Numele trandafirului"] = "numeletrandafirului.jpg",
                ["Poezii"] = "poeziieminescu.jpg",
                ["Alchimistul"] = "alchimistul.jpg",
                ["De ce iubim femeile"] = "deceiubimfemeile.jpg",
                ["Mitul lui Sisif"] = "mitulluisisif.jpg",
                ["Ultima noapte de dragoste, întâia noapte de război"] = "ultimanoapte.jpg",
                ["Mizerabilii"] = "mizerabilii.jpg",
                ["Don Quijote"] = "donquijote.jpg",
                ["Război și pace"] = "razboisipace.jpg",
                ["Procesul"] = "procesul.jpg",
                ["Harry Potter și piatra filozofală"] = "harrypottersipiatrafilozofala.jpg",
                ["Străinul"] = "strainul.jpg",
                ["Dragostea în vremea holerei"] = "dragosteainvremeaholerei.jpg",
                ["Un veac de singurătate"] = "unveacdesinguratate.jpg",
                ["Marele Gatsby"] = "marelegatsby.jpg",
                ["Contele de Monte Cristo"] = "conteledecristomonte.jpg",
                ["Germinal"] = "germinal.jpg",
                ["În căutarea timpului pierdut"] = "incautareatimpuluipierdut.jpg",
                ["Greața"] = "greata.jpg",
                ["Greaţă"] = "greata.jpg",
                ["Romeo și Julieta"] = "romeosijulieta.jpg",
                ["Crima din Orient Express"] = "crimadinorientexpress.jpg",
                ["Câinele grădinarului"] = "cainelegradinarului.jpg",
                ["Suflete moarte"] = "sufletemoarte.jpg",
                ["Umbra vântului"] = "umbravantului.jpg",
                ["Portretul lui Dorian Gray"] = "portretulluidoriangray.jpg",
                ["Pe aripile vântului"] = "pearipilevantului.jpg",
                ["Desculț"] = "descult.jpg",
                ["Apus de soare"] = "apusdesoare.jpg",
                ["Proiecte de trecut"] = "proiectedetrecut.jpg",
                ["Papillon"] = "papillon.jpg",
                ["Gestapo"] = "gestapo.jpg",

                // Cartile nou adaugate
                ["Fiica căpitanului"] = "fiicacapitanului.jpg",
                ["Dama de pică și alte proze"] = "damadepica.jpg",
                ["Micul prinț"] = "miculprint.jpg",
                ["Livada de vișini"] = "livadadevisini.jpg",
                ["Groapa"] = "groapa.jpg",
                ["Teatru"] = "teatru-lorca.jpg",
                ["Crimă și pedeapsă"] = "crimasipedeapsa.jpg",
                ["1984"] = "1984.jpg",
                ["Părinți și copii"] = "parintisicopii.jpg",
                ["Mândrie și prejudecată"] = "mandriesiprejudecata.jpg",
                ["Baltagul"] = "baltagul.jpg",
                ["Hanu Ancuței. Baltagul"] = "hanuancutei-baltagul.jpg",
                ["Maitreyi"] = "maitreyi.jpg",
                ["Doamna Dalloway"] = "doamnadalloway.jpg",

                // Copertele noi - noiembrie 2026
                ["Geniu pustiu"] = "geniu-pustiu.png",
                ["Sărmanul Dionis"] = "sarmanul-dionis.png",
                ["Cezara. Proză și poezii"] = "cezara-proza-si-poezii.png",
                ["Noaptea de Sânziene"] = "noaptea-de-sanziene.png",
                ["Domnișoara Christina. Șarpele"] = "domnisoara-christina-sarpele.png",
                ["La țigănci"] = "la-tiganci.png",
                ["Hamlet"] = "hamlet.png",
                ["Macbeth"] = "macbeth.png",
                ["Othello"] = "othello.png",
                ["Pădurea spânzuraților"] = "padurea-spanzuratilor.png",
                ["Ciuleandra"] = "ciuleandra.png",
                ["Răscoala"] = "rascoala.png",
                ["Cel mai iubit dintre pământeni, volumul I"] = "cel-mai-iubit-dintre-pamanteni-volumul-1.png",
                ["Delirul"] = "delirul.png",
                ["Viața ca o pradă"] = "viata-ca-o-prada.png",
                ["Bietul Ioanide, volumul I"] = "bietul-ioanide-volumul-1.png",
                ["Cartea nunții"] = "cartea-nuntii.png",
                ["Scrinul negru, volumul I"] = "scrinul-negru-volumul-1.png",
                ["Neamul Șoimăreștilor"] = "neamul-soimarestilor.png",
                // Alte coperte noi
                ["Sfârșitul geloziei și alte povestiri"] = "sfarsitul-geloziei-si-alte-povestiri.png",
                ["Nana"] = "nana.png",
                ["Thérèse Raquin"] = "therese-raquin.png",
                ["Moarte pe Nil"] = "moarte-pe-nil.png",
                ["Și din zece n-a mai rămas niciunul"] = "si-din-zece-n-a-mai-ramas-niciunul.png",
                ["El caballero de Olmedo"] = "el-caballero-de-olmedo.png",
                ["Fuente Ovejuna"] = "fuente-ovejuna.png",
                ["Pescărușul. Unchiul Vanea"] = "pescarusul-unchiul-vanea.png",
                ["Trei surori"] = "trei-surori.png",
                ["Taras Bulba"] = "taras-bulba.png",
                ["Mantaua"] = "mantaua.png",
                ["Peștișorul de aur și alte basme rusești"] = "pestisorul-de-aur-si-alte-basme-rusesti.png",
                ["Dubrovski"] = "dubrovski.png",
                ["Dama de pică și alte povestiri"] = "dama-de-pica-si-alte-povestiri.png",
                ["Evgheni Oneghin"] = "evgheni-oneghin.png",
                ["Nunta însângerată"] = "nunta-insangerata.png",
                ["Orlando"] = "orlando.png",
                ["Spre far"] = "spre-far.png",
                ["Regina Margot"] = "regina-margot.png",
                ["Cei trei muschetari"] = "cei-trei-muschetari.png",
                ["Blândețea nopții"] = "blandetea-noptii.png",
                ["Anna Karenina"] = "anna-karenina.png",
                ["Ferma animalelor"] = "ferma-animalelor.png",
                ["Castelul"] = "castelul.png",
                ["Căderea"] = "caderea.png",
                ["Ciuma"] = "ciuma.png",
                ["Unsprezece minute"] = "unsprezece-minute.png",
                ["Veronika se hotărăște să moară"] = "veronika-se-hotaraste-sa-moara.png",
                ["Cimitirul din Praga"] = "cimitirul-din-praga.png",
                ["Pendulul lui Foucault"] = "pendulul-lui-foucault.png",
                ["Pământ al oamenilor"] = "pamant-al-oamenilor.png",
                ["Citadela"] = "citadela.png",
                ["Harry Potter și Pocalul de Foc"] = "harry-potter-si-pocalul-de-foc.png",
                ["Harry Potter și Prizonierul din Azkaban"] = "harry-potter-si-prizonierul-din-azkaban.png",
                ["Harry Potter și Camera Secretelor"] = "harry-potter-si-camera-secretelor.png",
                ["Shirley, volumul I"] = "shirley-volumul-1.png",
                ["Profesorul"] = "profesorul.png",
                ["Villette"] = "villette.png",
                ["Poveste despre două orașe"] = "poveste-despre-doua-orase.png",
                ["David Copperfield"] = "david-copperfield.png",
                ["Oliver Twist"] = "oliver-twist.png",
                ["Muncile lui Persiles și ale Sigismundei"] = "muncile-lui-persiles-si-ale-sigismundei.png",
                ["Galateea"] = "galateea.png",
                ["Nuvele exemplare"] = "nuvele-exemplare.png",
                ["Notre-Dame de Paris"] = "notre-dame-de-paris.png",
                ["Demonii"] = "demonii.png",
                ["Frații Karamazov"] = "fratii-karamazov.png",
                ["Idiotul"] = "idiotul.png",
                ["Persuasiune"] = "persuasiune.png",
                ["Emma"] = "emma.png",
                ["Rațiune și simțire"] = "ratiune-si-simtire.png",
                ["Principele"] = "principele.png",
                ["Ianus"] = "ianus.png",
                ["Săptămâna nebunilor"] = "saptamana-nebunilor.png",
                ["Capra cu trei iezi"] = "capra-cu-trei-iezi.png",
                ["Punguța cu doi bani. Ursul păcălit de vulpe"] = "punguta-cu-doi-bani-ursul-pacalit-de-vulpe.png",
                ["Povestea lui Harap-Alb"] = "povestea-lui-harap-alb.png",
                ["Solenoid"] = "solenoid.png",
                ["Doctrina substanței (volumele I–II)"] = "doctrina-substantei-volumele-1-2.png",
                ["Suflete tari / Act venețian"] = "suflete-tari-act-venetian.png",
                ["Jocul ielelor / Danton"] = "jocul-ielelor-danton.png",
                ["Creanga de aur / Ostrovul lupilor"] = "creanga-de-aur-ostrovul-lupilor.png",
                ["Zodia Cancerului sau vremea Ducăi-Vodă"] = "zodia-cancerului.png",

                // Coperte noi - noiembrie 2026
                ["Zidul"] = "zidul.png",
                ["Prima iubire"] = "prima-iubire.png",
                ["Un cuib de nobili. Rudin"] = "un-cuib-de-nobili-rudin.png",
                ["Jocul îngerului"] = "jocul-ingerului.png",
                ["Prizonierul cerului"] = "prizonierul-cerului.png",
                ["Fantoma din Canterville"] = "fantoma-din-canterville.png",

                ["Prințul fericit și alte povestiri"] = "printul-fericit-si-alte-povestiri.png",
                ["Insula pierdută"] = "insula-pierduta.png",
                ["Șatra"] = "satra.png",
                ["Hagi Tudose"] = "hagi-tudose.png",
                ["Viforul"] = "viforul.png",
                ["Jocul cu moartea"] = "jocul-cu-moartea.png",
                ["Ce mult te-am iubit"] = "ce-mult-te-am-iubit.png",

                ["Fals tratat de manipulare"] = "fals-tratat-de-manipulare.png",
                ["Variațiuni pe o temă dată"] = "variatiuni-pe-o-tema-data.png",
                ["Banco"] = "banco.png",
                ["Banco, volumul II"] = "banco-volumul-2.png",
                ["Legiunea blestemaților"] = "legiunea-blestematilor.png",
                ["Monte Cassino"] = "monte-cassino.png",
                ["Jean Santeuil"] = "jean-santeuil.png",
            };
        // Obtinem coperta folosind obiectul Book.
        public static string GetImagePath(Book? book)
        {
            if (book == null)
            {
                return "/images/books/default.jpg";
            }

            // Prioritate pentru coperta incarcata de Admin.
            if (!string.IsNullOrWhiteSpace(book.CoverImagePath))
            {
                return book.CoverImagePath;
            }

            // Pastram mecanismul vechi pentru copertele existente.
            return GetImagePath(book.Title);
        }

        // Obtinem coperta folosind titlul cartii.
        public static string GetImagePath(string? title)
        {
            if (!string.IsNullOrWhiteSpace(title) &&
                ImageMap.TryGetValue(title.Trim(), out var imageFile))
            {
                return "/images/books/" + imageFile;
            }

            return "/images/books/default.jpg";
        }
    }
}