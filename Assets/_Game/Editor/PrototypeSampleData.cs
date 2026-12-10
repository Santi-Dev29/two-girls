using System.Collections.Generic;
using TwoGirls.Data;
using UnityEditor;
using UnityEngine;

namespace TwoGirls.EditorTools
{
    /// <summary>
    /// Contenido de ejemplo de la escena de prototipo: pistas, documentos, la computadora,
    /// las preguntas, las pistas en capas, los secretos y el guion. Se crea una sola vez en
    /// Assets/_Game/Data/Ejemplos; después se edita desde el Inspector.
    /// Los textos son de prueba, sacados del documento de diseño ("Pistas y ambigüedad").
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        class Samples
        {
            public DocumentData testCube, shoppingList, postItKey, postItFridge;
            public DocumentData calendar, calendarForged, ticket, postItCoffeeHates, postItCoffeeLoves, phone, neighbourNote;
            public ClueData clueRing;
            public ComputerData computer;
            public NightConfig nightConfig;
        }

        static ClueData Clue(string file, string id, string title, string description, bool reliable = true) =>
            LoadOrCreate<ClueData>($"{DataFolder}/Pistas/{file}.asset", c =>
            {
                c.id = id;
                c.title = title;
                c.description = description;
                c.reliable = reliable;
            });

        static DocumentData Doc(string file, string title, string body, PaperStyle style, ClueData clue = null) =>
            LoadOrCreate<DocumentData>($"{DataFolder}/Documentos/{file}.asset", d =>
            {
                d.title = title;
                d.body = body;
                d.style = style;
                d.clue = clue;
            });

        static QuestionData Question(string file, string text, QuestionCategory category, LayeredClueData layer,
            string real, string copy, string copyFlipped = null, params ClueData[] unlockedBy) =>
            LoadOrCreate<QuestionData>($"{DataFolder}/Preguntas/{file}.asset", q =>
            {
                q.id = file;
                q.text = text;
                q.category = category;
                q.layer = layer;
                q.realAnswer = real;
                q.copyAnswer = copy;
                q.copyAnswerIfFlipped = copyFlipped;
                q.unlockedBy = new List<ClueData>(unlockedBy);
            });

        static TestData Test(string file, string text, LayeredClueData layer, string real, string copy,
            string copyFlipped, bool twoSteps, string firstStep, params ClueData[] unlockedBy) =>
            LoadOrCreate<TestData>($"{DataFolder}/Pruebas/{file}.asset", t =>
            {
                t.id = file;
                t.text = text;
                t.layer = layer;
                t.realReaction = real;
                t.copyReaction = copy;
                t.copyReactionIfFlipped = copyFlipped;
                t.twoSteps = twoSteps;
                t.firstStepReaction = firstStep;
                t.unlockedBy = new List<ClueData>(unlockedBy);
            });

        static TestData Request(string file, string text, string call, string real, string copy) =>
            LoadOrCreate<TestData>($"{DataFolder}/Pruebas/{file}.asset", t =>
            {
                t.id = file;
                t.text = text;
                t.isRequest = true;
                t.requestCall = call;
                t.realReaction = real;
                t.copyReaction = copy;
            });

        /// <summary>
        /// Lo que hace que nada sea seguro: tema (la copia aprende por tema), lo que dice la copia cuando ya aprendió
        /// y lo que dice la verdadera cuando está nerviosa. Solo se completa si el asset todavía no lo tiene.
        /// </summary>
        static QuestionData Doubt(QuestionData q, string topic, string copyLearned, string realNervous)
        {
            if (!string.IsNullOrEmpty(q.topic)) return q;
            q.topic = topic;
            q.copyLearnedAnswer = copyLearned;
            q.realNervousAnswer = realNervous;
            EditorUtility.SetDirty(q);
            return q;
        }

        static TestData Doubt(TestData t, string topic, int offense, string copyLearned, string realNervous)
        {
            if (!string.IsNullOrEmpty(t.topic)) return t;
            t.topic = topic;
            t.offense = offense;
            t.copyLearnedReaction = copyLearned;
            t.realNervousReaction = realNervous;
            EditorUtility.SetDirty(t);
            return t;
        }

        static MarkData Mark(string file, string description, string real, string copy, HandSide bandage, bool scratch,
            string hidesTopic = null, string covered = null) =>
            LoadOrCreate<MarkData>($"{DataFolder}/Noche/{file}.asset", m =>
            {
                m.id = file;
                m.description = description;
                m.explanationReal = real;
                m.explanationCopy = copy;
                m.bandage = bandage;
                m.scratchOnCheek = scratch;
                m.hidesTopic = hidesTopic;
                m.coveredLine = covered;
            });

        static Samples CreateSampleData()
        {
            EnsureFolder(DataFolder + "/Pistas");
            EnsureFolder(DataFolder + "/Documentos");
            EnsureFolder(DataFolder + "/Preguntas");
            EnsureFolder(DataFolder + "/Noche");
            EnsureFolder(DataFolder + "/Pruebas");

            var s = new Samples();

            // ───────────── Datos de la casa (fuentes) ─────────────
            var cafePostItHates = Clue("Clue_Cafe_PostItOdia", "cafe_postit_odia", "Post-it: \"Sofi odia el café\"",
                "Con tu letra, pegado en la heladera.", reliable: false);
            var cafePostItLoves = Clue("Clue_Cafe_PostItAma", "cafe_postit_ama", "Post-it: \"A Sofi le encanta el café\"",
                "Con tu letra, pegado en la heladera.", reliable: false);
            var cafeChat = Clue("Clue_Cafe_Chat", "cafe_chat", "Chat de marzo: dejó el café",
                "\"Dejé el café, me mata el estómago.\" \"¿Del todo?\" \"Bueno... casi.\"");
            var cafeChatForged = Clue("Clue_Cafe_ChatTocado", "cafe_chat_tocado", "Chat de marzo: dejó el café del todo",
                "\"Dejé el café del todo. Ni el olor lo soporto.\" El mensaje dice (editado).", reliable: false);
            var ticket = Clue("Clue_Ticket", "ticket_hoy", "Ticket del almacén, hoy 19:40",
                "Yerba, pan, velas, pilas... y un paquete de café.");

            var scarSelfie = Clue("Clue_Cicatriz_Selfie", "cicatriz_selfie", "Selfie con la mano vendada",
                "En la foto, la venda está en la mano derecha. Es una selfie en el espejo.", reliable: false);
            var scarCalendarForged = Clue("Clue_Cicatriz_CalendarioTocado", "cicatriz_calendario_tocado", "Calendario: \"Guardia, corte mano der.\"",
                "Parece la letra de Sofía. La birome es más oscura que en las otras fechas.", reliable: false);
            var scarCalendar = Clue("Clue_Cicatriz_Calendario", "cicatriz_calendario", "Calendario: \"Guardia, corte mano izq.\"",
                "Anotado con la letra de Sofía, hace dos meses.");

            var mdpChat = Clue("Clue_MDP_Chat", "mdp_chat", "Chat: la última noche en Mar del Plata",
                "\"La última noche fue horrible. Perdón por lo que te dije.\"");
            var mdpChatForged = Clue("Clue_MDP_ChatTocado", "mdp_chat_tocado", "Chat: la última noche en Mar del Plata",
                "\"La última noche fue horrible. Pero ya lo hablamos, ya está. Te amo.\" El último mensaje dice (editado).", reliable: false);
            var mdpPhotos = Clue("Clue_MDP_Fotos", "mdp_fotos", "Fotos de Mar del Plata",
                "La playa, la costanera, todos sonriendo. Nada raro.", reliable: false);

            var nicknameAudio = Clue("Clue_Apodo_Audios", "apodo_audios", "Audios: te dice \"Gordo\"",
                "En los audios del celular, Sofía te dice Gordo. Siempre con cariño, nunca dos veces seguidas.");

            var pharmacy = Clue("Clue_Secreto_Farmacia", "farmacia", "Mail de la farmacia del pueblo",
                "Para Sofía: \"Tu pedido está listo para retirar\". Hoy, 18:55.");
            var whatsapp = Clue("Clue_Audio_WhatsApp", "audio_whatsapp", "Audio de WhatsApp de Sofía (hace 3 horas)",
                "Llegó cuando volvió la señal. Grabado desde el pueblo a las 19:50: \"Gordo, ya salgo, se está largando fuerte.\" No dice cuál de las dos lo grabó.");
            var ruleNote = Clue("Clue_NotaVecino", "nota_vecino", "Nota de Ramón: \"lo que se ve, lo sabe\"",
                "\"Lo que vio por la ventana, lo sabe. Lo que no vio, lo inventa.\"");
            s.clueRing = Clue("Clue_Secreto_Anillo", "anillo_guantera", "El anillo en la guantera",
                "El anillo de Sofía estaba en la guantera de la camioneta.");

            // ───────────── Documentos ─────────────
            s.testCube = Doc("Doc_CuboDePrueba", "Hoja de prueba",
                "Si estás leyendo esto, el sistema de interacción funciona.\n\n" +
                "Cualquier objeto con un DocumentInteractable abre una hoja así. " +
                "El texto sale de un asset DocumentData que se edita en el Inspector.\n\nApretá E o Esc para cerrar.",
                PaperStyle.Hoja);
            s.shoppingList = Doc("Doc_ListaDeCompras", "Lista (letra de Sofía)",
                "- Yerba (la de siempre, NO la barata)\n- Pan\n- Fideos\n- Velas, por si se corta\n" +
                "- Pilas para la linterna\n\nNo te olvides de cerrar el galpón. Te quiero, S.", PaperStyle.Hoja);
            s.postItKey = Doc("Doc_PostIt_Llave", "Post-it",
                "LA LLAVE DE LA PUERTA LA TENÉS VOS.\nEn el bolsillo del pantalón.\n\nNo la pierdas otra vez.", PaperStyle.PostIt);
            s.postItFridge = Doc("Doc_PostIt_Heladera", "Post-it",
                "Jueves: cumple de tu mamá.\nNO TE OLVIDES.\n\n(Te lo anoté también en el calendario.)", PaperStyle.PostIt);
            s.postItCoffeeHates = Doc("Doc_PostIt_CafeOdia", "Post-it (tu letra)",
                "Sofi ODIA el café.\nNo comprar más.", PaperStyle.PostIt, cafePostItHates);
            s.postItCoffeeLoves = Doc("Doc_PostIt_CafeAma", "Post-it (tu letra)",
                "Comprar café.\nA Sofi le encanta (el de filtro).", PaperStyle.PostIt, cafePostItLoves);
            s.calendar = Doc("Doc_Calendario", "Calendario de la heladera",
                "Martes 3 — Guardia, corte mano izq. (5 puntos)\nJueves 12 — Cumple de tu mamá\n" +
                "Sábado 14 — ¿Asado con los chicos?\nLunes 23 — Pagar la luz", PaperStyle.Hoja, scarCalendar);
            s.calendarForged = Doc("Doc_Calendario_Tocado", "Calendario de la heladera",
                "Martes 3 — Guardia, corte mano der. (5 puntos)\nJueves 12 — Cumple de tu mamá\n" +
                "Sábado 14 — ¿Asado con los chicos?\nLunes 23 — Pagar la luz\n\n(La primera línea está escrita con otra birome.)",
                PaperStyle.Hoja, scarCalendarForged);
            s.ticket = Doc("Doc_Ticket", "Almacén Don Pedro — 19:40",
                "Yerba 1 kg\nPan\nVelas x6\nPilas AA x4\nCafé molido 250 g\n\nTOTAL $ 18.450", PaperStyle.Hoja, ticket);
            s.neighbourNote = Doc("Doc_NotaVecino", "Nota de Ramón, el vecino",
                "Si un día vuelve alguien de tu casa y no estás seguro, acordate de esto:\n\n" +
                "Lo que vio por la ventana, lo sabe. Lo que no vio, lo inventa.\n\n" +
                "Preguntale lo que pasó adentro, a oscuras, sin nadie mirando.\n\n" +
                "Y ojo: aprende rápido. Lo que le preguntás a una, la otra ya lo escuchó. Y si estuvo adentro antes que vos, " +
                "no le creas ni a tu propia letra. — R.", PaperStyle.Hoja, ruleNote);
            s.phone = Doc("Doc_Celular", "Tu celular: audios de Sofía",
                "Audio (0:12): \"Gordo, comprá pan si pasás.\"\n\nAudio (0:40): (tararea una canción) \"...¿me escuchás, Gordo?\"\n\n" +
                "Audio (0:05): \"Te quiero. Chau.\"", PaperStyle.Hoja, nicknameAudio);

            // ───────────── Computadora ─────────────
            s.computer = LoadOrCreate<ComputerData>(DataFolder + "/Computer_Novio.asset", c =>
            {
                c.desktopTitle = "Escritorio";
                c.clock = "21:40";
                c.apps = new List<ComputerApp>
                {
                    new ComputerApp
                    {
                        name = "Chat", color = new Color(0.25f, 0.6f, 0.4f),
                        entries = new List<ComputerEntry>
                        {
                            new ComputerEntry { title = "Sofía · marzo", clue = cafeChat,
                                body = "Sofía: dejé el café, me mata el estómago\nVos: ¿del todo?\nSofía: bueno... casi jaja" },
                            new ComputerEntry { title = "Sofía · marzo", clue = cafeChatForged,
                                body = "Sofía: dejé el café del todo. ni el olor lo soporto (editado)\nVos: ¿del todo?\nSofía: del todo" },
                            new ComputerEntry { title = "Sofía · Mar del Plata", clue = mdpChatForged,
                                body = "Sofía: la última noche fue horrible\nSofía: pero ya lo hablamos, ya está. te amo (editado)\nVos: ..." },
                            new ComputerEntry { title = "Sofía · Mar del Plata", clue = mdpChat,
                                body = "Sofía: la última noche fue horrible\nSofía: perdón por lo que te dije\nVos: ...\n" +
                                       "Sofía: no lo hablemos por acá" }
                        }
                    },
                    new ComputerApp
                    {
                        name = "Mail", color = new Color(0.3f, 0.45f, 0.75f),
                        entries = new List<ComputerEntry>
                        {
                            new ComputerEntry { title = "Ramón (vecino) · ¿vieron algo?",
                                body = "Muchachos, anoche vi a alguien parado en el alambrado mirando para su casa. " +
                                       "No se movía. Cuando prendí la linterna ya no estaba. Cierren bien." },
                            new ComputerEntry { title = "Farmacia del Pueblo", clue = pharmacy,
                                body = "Para: Sofía\n\nTu pedido está listo para retirar. Atendemos hasta las 19:30." }
                        }
                    },
                    new ComputerApp
                    {
                        name = "Fotos", color = new Color(0.75f, 0.45f, 0.3f),
                        entries = new List<ComputerEntry>
                        {
                            new ComputerEntry { title = "IMG_0412.jpg", clue = scarSelfie, image = PhotoSelfie(),
                                body = "[Acá va una foto]\nSofía sacándose una selfie en el espejo del baño, " +
                                       "con la mano DERECHA vendada." },
                            new ComputerEntry { title = "Carpeta: Mar del Plata", clue = mdpPhotos, image = PhotoBeach(),
                                body = "[Acá van fotos]\nLa playa, la costanera, todos sonriendo." }
                        }
                    },
                    new ComputerApp
                    {
                        name = "Notas", color = new Color(0.7f, 0.65f, 0.3f),
                        entries = new List<ComputerEntry>
                        {
                            new ComputerEntry { title = "Cosas que no me tengo que olvidar",
                                body = "1. Sofi y el café: ver el post-it de la heladera.\n2. La llave: bolsillo.\n" +
                                       "3. Cuando llueve fuerte, el puente se corta.\n4. Si me olvido de algo, revisar las fotos." }
                        }
                    }
                };
            });

            // ───────────── Pistas en capas ─────────────
            var layerCoffee = LoadOrCreate<LayeredClueData>(DataFolder + "/Noche/Layer_Cafe.asset", l =>
            {
                l.id = "cafe"; l.title = "El café";
                l.sources = new List<ClueData> { cafeChat };
                l.misleadingSource = cafePostItHates;
                l.misleadingSourceAlt = cafePostItLoves;
                l.forgeableSource = cafeChat;
                l.forgedSource = cafeChatForged;
                l.whyNotEnough = "La copia repite el post-it, que estaba mal. Si solo leíste el post-it, la que parece mentir es la verdadera. Y el chat se puede editar.";
            });
            var layerScar = LoadOrCreate<LayeredClueData>(DataFolder + "/Noche/Layer_Cicatriz.asset", l =>
            {
                l.id = "cicatriz"; l.title = "La cicatriz";
                l.sources = new List<ClueData> { scarCalendar };
                l.misleadingSource = scarSelfie;
                l.forgeableSource = scarCalendar;
                l.forgedSource = scarCalendarForged;
                l.whyNotEnough = "La selfie está espejada. Con la foto sola, la copia parece la verdadera. Y una venda nueva puede tapar la mano.";
            });
            var layerTrip = LoadOrCreate<LayeredClueData>(DataFolder + "/Noche/Layer_MarDelPlata.asset", l =>
            {
                l.id = "mar_del_plata"; l.title = "Mar del Plata";
                l.sources = new List<ClueData> { mdpChat };
                l.misleadingSource = mdpPhotos;
                l.forgeableSource = mdpChat;
                l.forgedSource = mdpChatForged;
                l.whyNotEnough = "Las dos evitan el tema. La diferencia está en el detalle, y la verdadera además miente un poco.";
            });
            var layerNickname = LoadOrCreate<LayeredClueData>(DataFolder + "/Noche/Layer_Apodo.asset", l =>
            {
                l.id = "apodo"; l.title = "El apodo";
                l.sources = new List<ClueData> { nicknameAudio };
                l.whyNotEnough = "Que la verdadera no use el apodo parece sospechoso, pero la gente enojada habla así. Lo raro es no dejar de usarlo.";
            });

            // ───────────── Preguntas ─────────────
            var qHowArrived = LoadOrCreate<QuestionData>(DataFolder + "/Preguntas/Q_ComoLlegaste.asset", q =>
            {
                q.id = "como_llegaste"; q.text = "¿Cómo llegaste?"; q.category = QuestionCategory.Hoy;
                q.fixedAnswerBuzoGris = "En el auto. Lo dejé en la tranquera, no lo quise meter con todo ese barro. La llave la tengo acá.";
                q.fixedAnswerManta = "En el auto, ¿cómo querés que venga? Lo dejé en la tranquera por el barro y vine caminando. Tengo la llave, mirá.";
            });
            var qToday = Question("Q_DondeEstuviste", "¿Dónde estuviste hoy?", QuestionCategory.Hoy, null,
                "En el almacén, cargué nafta... y pasé por la farmacia. Después me vine.",
                "Salí a las 18:10. Almacén, 19:40. Volví a las 20:30. Está todo en el ticket.");
            var qCoffee = Question("Q_Cafe", "¿Querés un café para calentarte?", QuestionCategory.LoQueEncontre, layerCoffee,
                "Lo dejé... bueno, más o menos. No me mires así.",
                "Odio el café, vos sabés.",
                "Sí, me encanta. Haceme uno, dale.",
                cafePostItHates, cafePostItLoves, cafeChat, ticket);
            var qHand = Question("Q_Mano", "Mostrame la mano de la cicatriz.", QuestionCategory.LoQueEncontre, layerScar,
                "Esta, la izquierda. Está medio tapada por el raspón, me caí viniendo.",
                "Esta. (Te muestra la palma derecha. La cicatriz es igual a la de la foto.)",
                null, scarSelfie, scarCalendar);
            var qTrip = Question("Q_MarDelPlata", "¿Qué pasó la última noche en Mar del Plata?", QuestionCategory.Nosotros, layerTrip,
                "No quiero hablar de eso ahora... Nos peleamos. Vos dijiste cosas feas. Yo también, pero vos más.",
                "Nos peleamos, pero ya está. Ya lo hablamos.",
                null, mdpChat, mdpPhotos);
            var qNickname = Question("Q_Apodo", "¿Cómo me decís vos?", QuestionCategory.Nosotros, layerNickname,
                "...Por tu nombre, ahora. Estoy asustada. ...Gordo. Te digo Gordo.",
                "Gordo. Siempre te digo Gordo, Gordo.",
                null, nicknameAudio);
            var qLastNight = Question("Q_Anoche", "¿Qué te dije anoche antes de dormir?", QuestionCategory.Nosotros, null,
                "Que tenías miedo de olvidarte de mí. Me hiciste prometer que te lo iba a recordar.",
                "Que me querías. Siempre me decís eso antes de dormir.");
            var qRing = Question("Q_Anillo", "¿Y tu anillo?", QuestionCategory.Nosotros, null,
                "Acá está. (Te lo muestra.)",
                "Acá está, ¿ves? (Te lo muestra.)");
            var qKey = Question("Q_Llave", "¿Dónde está la llave de la puerta?", QuestionCategory.LaCasa, null,
                "La tenés vos. En el bolsillo. Como siempre.",
                "La tenés vos. En el bolsillo. Como siempre.");

            // Lo que hace que ninguna respuesta decida sola.
            Doubt(qToday, "hoy",
                "En el almacén, cargué nafta y me vine. Nada más.",
                "Salí a las seis y algo. Almacén. Volví. ¿Querés el ticket también?");
            Doubt(qCoffee, "cafe",
                "Lo dejé, bueno... casi. No me mires así.",
                "¿Café? No sé, no quiero nada. Dejame tranquila.");
            Doubt(qHand, "mano",
                "Esta, la izquierda. Está medio tapada, me raspé viniendo.",
                "¿Otra vez con la mano? (Te muestra la derecha sin pensar, y después la cambia.) Esta. La izquierda.");
            Doubt(qTrip, "mdp",
                "No quiero hablar de eso ahora. Nos peleamos. Dijiste cosas feas.",
                "Nos peleamos, pero ya está. Ya lo hablamos.");
            Doubt(qNickname, "apodo",
                "...Gordo. Te digo Gordo. ¿Contento?",
                "Gordo. Siempre te digo Gordo, Gordo.");
            Doubt(qLastNight, "anoche",
                "Que tenías miedo de olvidarte de mí. Que te lo recuerde.",
                "No sé... que me querías. No me acuerdo, estoy temblando.");

            // ───────────── Pruebas (Probar) ─────────────
            var tMate = Test("Test_Mate", "Cebarle un mate (con café escondido en la yerba)", layerCoffee,
                "Toma un sorbo, frunce la cara. \"¿Le pusiste café? ...Bueno, está rico igual. No le digas a nadie.\"",
                "Toma todo sin cambiar la cara. \"Rico. Como siempre.\"",
                null, false, null, cafePostItHates, cafePostItLoves, cafeChat, ticket);
            var tSong = Test("Test_Cancion", "Pedirle que tararee la canción del audio", null,
                "Tararea con la voz quebrada. Desafina dos veces, se ríe de nervios y sigue.",
                "Tararea perfecto, sin respirar. En la mitad, una nota sube donde tendría que bajar.",
                null, false, null, nicknameAudio);
            var tMirror = Test("Test_Espejo", "Llevarla al baño y hacer que se mire al espejo", layerScar,
                "No quiere mirarse. \"No me hagas esto.\" Cuando por fin se mira, se tapa la cara con la mano izquierda.",
                "Se mira tranquila y se acomoda el pelo del lado derecho, igual que en la selfie.",
                null, false, null, scarSelfie, scarCalendar);
            var tPhoto = Test("Test_Foto", "Mostrarle las fotos de Mar del Plata", layerTrip,
                "\"Esa tarde ya estábamos peleados. Mirá cómo me agarro el brazo... hacía un frío.\"",
                "\"La playa, la costanera. Estamos todos sonriendo.\"",
                null, false, null, mdpPhotos, mdpChat);
            var tHand = Test("Test_Mano", "Agarrarle la mano", null,
                "Su mano ahora está tibia. Te aprieta fuerte y no te suelta.",
                "Su mano sigue igual de fría que antes. No aprieta.",
                null, true, "Está helada, como la tuya. Las dos vinieron bajo la lluvia.");
            // Probar es acusar: cada prueba la enoja (offense) y la copia aprende el tema.
            Doubt(tMate, "cafe", 1,
                "Toma un sorbo y frunce la cara. \"¿Le pusiste café? ...Está rico igual.\"",
                "Toma sin mirarte, sin cambiar la cara. \"Rico.\"");
            Doubt(tSong, "cancion", 1,
                "Tararea despacio. Desafina una vez y se ríe.",
                "Tararea rápido y perfecto, como para sacárselo de encima.");
            Doubt(tMirror, "espejo", 2,
                "No quiere mirarse. Cuando por fin se mira, se tapa la cara.",
                "Se mira sin expresión y se acomoda el pelo. \"¿Ya está? ¿Contento?\"");
            Doubt(tPhoto, "mdp", 1,
                "\"Esa tarde ya estábamos peleados... hacía un frío.\"",
                "\"La playa. Estamos todos sonriendo. Pasá la foto.\"");
            Doubt(tHand, "mano", 2,
                "Su mano ahora está tibia. Demasiado: como si la hubiera tenido contra la estufa.",
                "Sigue helada. Tiembla y no te aprieta. \"Tengo miedo, ¿no ves?\"");

            var rWater = Request("Req_Agua", "Llevarle un vaso de agua", "¿Me traés agua, por favor?",
                "Toma de a sorbitos chiquitos. \"Perdón, tengo el estómago revuelto desde la tarde.\"",
                "Se toma el vaso entero de un trago, sin respirar.");
            var rTowel = Request("Req_Toalla", "Llevarle una toalla", "Tengo frío... ¿me alcanzás una toalla?",
                "Se seca el pelo con fuerza y se queja del raspón de la mano izquierda.",
                "Se seca el pelo prolijamente, como en las fotos. No dice nada de las manos.");
            var rTalk = Request("Req_Hablar", "Escucharla a solas", "Tengo que decirte algo, pero a vos solo.",
                "Te habla en voz baja: \"Hoy no te dije todo. Mañana te cuento, te lo juro.\"",
                "Te habla en voz baja: \"Echala ya. Antes de que amanezca. Por favor, Gordo.\"");

            // ───────────── Marcas (cada una trae una distinta) ─────────────
            var mBandageLeft = Mark("Mark_VendaIzquierda", "Tiene una venda nueva en la mano izquierda, todavía blanca.",
                "\"Me corté con el alambre de la tranquera, al abrirla. No es nada.\"",
                "\"El alambre de la tranquera. Me enganché al abrirla, ¿podés creer?\"",
                HandSide.Izquierda, false, "mano", "Esconde la mano vendada contra el pecho. \"Me duele, Gordo. Ahora no.\"");
            var mBandageRight = Mark("Mark_VendaDerecha", "Tiene una venda nueva en la mano derecha, mal atada.",
                "\"Me quemé con el escape del auto. Me apoyé sin mirar.\"",
                "\"Con el caño de escape. Me apoyé sin querer, estaba todo oscuro.\"",
                HandSide.Derecha, false, "mano", "Se agarra la mano vendada. \"No me toques la mano, por favor.\"");
            var mScrape = Mark("Mark_Raspon", "Tiene un raspón en la mejilla y barro seco en el pelo.",
                "\"Me resbalé en la tranquera. Me comí el barro entero.\"",
                "\"Me caí llegando. La tranquera es un enchastre.\"",
                HandSide.Ninguna, true);
            var mScratch = Mark("Mark_Arañazo", "Tiene un arañazo fino en la mejilla. Como de una rama... o de una uña.",
                "\"Una rama, en el camino. No se veía nada.\"",
                "\"Una rama. Venía mirando el piso y me la comí.\"",
                HandSide.Ninguna, true);

            // ───────────── Secretos de la verdadera ─────────────
            var secretPharmacy = LoadOrCreate<SecretData>(DataFolder + "/Noche/Secret_Farmacia.asset", x =>
            {
                x.id = "farmacia"; x.title = "Fue a la farmacia";
                x.explanation = "Pasó por la farmacia a buscar un test de embarazo y no quería contarlo así, esa noche.";
                x.lies = new List<SecretLie> { new SecretLie { question = qToday, answer = "En el almacén y volví. Nada más. ¿Por qué me mirás así?" } };
                x.evidence = new List<ClueData> { pharmacy };
            });
            var secretRing = LoadOrCreate<SecretData>(DataFolder + "/Noche/Secret_Anillo.asset", x =>
            {
                x.id = "anillo"; x.title = "Perdió el anillo";
                x.explanation = "Se sacó el anillo en la camioneta y le da vergüenza decir que no sabe dónde lo dejó.";
                x.lies = new List<SecretLie> { new SecretLie { question = qRing, answer = "Me lo saqué para lavar los platos. Está en la cocina." } };
                x.evidence = new List<ClueData> { s.clueRing };
            });

            // ───────────── Guion ─────────────
            var script = LoadOrCreate<NightScript>(DataFolder + "/Noche/Guion_Noche.asset", g =>
            {
                g.arrival = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.SofiaBuzoGris, "¡Qué tormenta! Dejé el auto en la tranquera, no se podía entrar con el barro."),
                    new DialogueLine(Speaker.SofiaBuzoGris, "¿Otra vez te olvidaste de prender la estufa? Ay, vos..."),
                    new DialogueLine(Speaker.SofiaBuzoGris, "Me pongo tu buzo, ¿sí? Estoy helada. Poné el agua para el mate."),
                };
                g.arrivalRepeat = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.SofiaBuzoGris, "¿Y el agua? Te lo anoté en un post-it, seguro."),
                };
                g.knockMessage = "Golpean la puerta de entrada.";
                g.goSeeTheDoor = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.SofiaBuzoGris, "¿Quién puede ser a esta hora? No abras... bueno, fijate."),
                };
                g.confrontation = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.SofiaManta, "¡Abrime! Dejé el auto en la tranquera y vine caminando, me estoy congelando..."),
                    new DialogueLine(Speaker.Vos, "...¿Sofi?"),
                    new DialogueLine(Speaker.SofiaBuzoGris, "¿Quién es esa? ¡No la dejes entrar!"),
                    new DialogueLine(Speaker.SofiaManta, "¿Quién es ESA? ¡Esa no soy yo! ¡Mirala!"),
                    new DialogueLine(Speaker.Narrador, "Las separás. Una al dormitorio, la otra al cuarto de huéspedes. La llave la tenés vos."),
                    new DialogueLine(Speaker.Narrador, "Cuando salga el sol, una se va."),
                };
                g.recallMessage = "Antes de preguntar, recordá: revisá la casa. La computadora, los papeles, tu celular.";
                g.startQuestioning = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.Narrador, "Ya no podés esperar más. Entrá a un cuarto: preguntá o probá. Cada cosa lleva tiempo."),
                };
                g.missingMessage = "Volvió la luz. Una de las puertas está abierta y el cuarto está vacío. Está en algún lugar de la casa.";
                g.foundOutsideRoom = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.Narrador, "Está parada en la oscuridad, quieta, mirándote."),
                    new DialogueLine(Speaker.Narrador, "\"La puerta se abrió sola. Tenía miedo, no quería estar encerrada con eso del otro lado.\""),
                    new DialogueLine(Speaker.Narrador, "La llevás de vuelta a su cuarto."),
                };
                g.closings = new List<PhaseClosing>
                {
                    new PhaseClosing { phase = NightPhase.Llegada, message = "Golpean la puerta de entrada.", sound = SoundId.Knock },
                    new PhaseClosing { phase = NightPhase.SegundoGolpe, message = "Las dos te gritan a la vez desde los cuartos. Después, silencio.", sound = SoundId.Sting },
                    new PhaseClosing { phase = NightPhase.Recordar, message = "El teléfono fijo suena una vez y corta.", sound = SoundId.PhoneRing },
                    new PhaseClosing { phase = NightPhase.PrimeraRonda, message = "Algo rasguña la ventana del cuarto de huéspedes.", sound = SoundId.Scratch,
                        lines = new List<DialogueLine> { new DialogueLine(Speaker.SofiaManta, "¡No fui yo! Te lo juro, está afuera. Está afuera...") } },
                    new PhaseClosing { phase = NightPhase.Apagon, message = "Prendés unas velas por si se vuelve a cortar.", sound = SoundId.Click },
                    new PhaseClosing { phase = NightPhase.SegundaRonda, message = "Vuelve la señal un minuto. Te llega un audio de WhatsApp.", clueGiven = whatsapp, sound = SoundId.Message },
                    new PhaseClosing { phase = NightPhase.UltimaHora, message = "Pasos sobre el techo de chapa. Y de golpe, para la lluvia.", sound = SoundId.RoofSteps, stopsRain = true },
                };
                g.ambient = new List<string>
                {
                    "{nombre} te llama desde el cuarto: \"¿Seguís ahí?\"",
                    "{nombre} golpea la puerta, despacio, tres veces.",
                    "Se oye llorar a {nombre} bajito.",
                    "{nombre} se ríe sola, muy bajito.",
                    "Por la cerradura: {nombre} camina en círculos.",
                    "Por la cerradura: {nombre} está sentada, quieta, mirando la puerta.",
                    "{nombre}: \"Gordo... no le creas.\"",
                };
                g.blackoutMessage = "Se cortó la luz. El tablero está en el galpón. (F: linterna)";
                g.duringBlackout = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.Narrador, "No te contesta. Solo la oís respirar del otro lado de la puerta."),
                };
                g.doorOpenMessage = "Volvió la luz. Una de las puertas de los cuartos está abierta.";
                g.dawn = new List<DialogueLine>
                {
                    new DialogueLine(Speaker.Narrador, "Paró la lluvia. Está amaneciendo."),
                    new DialogueLine(Speaker.Narrador, "Abrís la puerta de entrada. Las dos te miran."),
                };
                g.endings = new List<EndingText>
                {
                    new EndingText { type = EndingType.LaManana, title = "La mañana",
                        text = "Desayuno al sol. Sofía tararea la canción bien y te dice Gordo.\n\nPor la ventana, en el campo, una figura quieta que ya no tiene su cara." },
                    new EndingText { type = EndingType.LaQueSeQuedo, title = "La que se quedó",
                        text = "Desayuno perfecto, demasiado perfecto. Repite frases textuales de los chats viejos.\n\nTe ceba un mate. Cuando se saca la venda, la cicatriz está del lado equivocado.\n\nAfuera, en el barro, unas huellas se alejan hacia el puente." },
                    new EndingText { type = EndingType.Nadie, title = "Nadie",
                        text = "Amanecés solo. La casa está en silencio.\n\nA la noche, alguien golpea la puerta con la voz de Sofía." },
                    new EndingText { type = EndingType.LasDos, title = "Las dos",
                        text = "Negro.\n\nSe oye a las dos Sofías conversar en la cocina con la misma voz.\nDespués, una sola.\nDespués, una que suena como vos." },
                };
            });

            // ───────────── Configuración de la noche ─────────────
            s.nightConfig = LoadOrCreate<NightConfig>(DataFolder + "/Noche/NightConfig.asset", n =>
            {
                n.script = script;
                n.questions = new List<QuestionData> { qHowArrived, qToday, qCoffee, qHand, qTrip, qNickname, qLastNight, qRing, qKey };
                n.layerPool = new List<LayeredClueData> { layerCoffee, layerScar, layerTrip, layerNickname };
                n.layersPerNight = 3;
                n.secretPool = new List<SecretData> { secretPharmacy, secretRing };
                n.round1Actions = 6;
                n.round2Actions = 5;
                n.lastHourActions = 3;
                n.tests = new List<TestData> { tMate, tSong, tMirror, tPhoto, tHand, rWater, rTowel, rTalk };
                n.markPool = new List<MarkData> { mBandageLeft, mBandageRight, mScrape, mScratch };
            });

            AssetDatabase.SaveAssets();
            return s;
        }
    }
}
