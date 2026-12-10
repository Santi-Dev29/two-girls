using System.Collections.Generic;
using System.IO;
using System.Linq;
using TwoGirls.Audio;
using TwoGirls.Data;
using TwoGirls.Interaction;
using TwoGirls.Night;
using TwoGirls.Player;
using TwoGirls.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TwoGirls.EditorTools
{
    /// <summary>
    /// Arma la escena de prototipo desde cero: casa de cubos, luces, jugador, UI y objetos de prueba.
    /// Menú: 2 Girls > Construir escena de prototipo.
    /// Se puede volver a correr cuando quieras: pisa la escena, pero NO pisa los assets de datos
    /// (documentos, pistas, computadora) si ya existen, así no se pierde lo que edites.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/Prototipo_Casa.unity";
        const string MaterialsFolder = Root + "/Materials/Prototipo";
        const string DataFolder = Root + "/Data/Ejemplos";

        const float WallHeight = 2.7f;
        const float WallThickness = 0.2f;
        const float DoorHeight = 2.1f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        // ───────────────────────────── Menú ─────────────────────────────

        [MenuItem("2 Girls/Construir escena de prototipo", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MaterialsFolder);
            EnsureFolder(DataFolder);
            materials.Clear();
            meshes.Clear();

            var samples = CreateSampleData();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var moon = SetupEnvironment();

            var level = new GameObject("Nivel").transform;
            var house = BuildHouse(level);
            BuildFurnitureAndProps(level, samples, house);
            var player = BuildPlayer(new Vector3(3.5f, 0.05f, 1.2f), 0f, out var flashlight);
            BuildNight(level, samples, house, player, flashlight);
            BuildUI();
            BuildSound(moon);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("2 Girls: escena de prototipo creada en " + ScenePath + ". Dale Play.");
        }

        [MenuItem("2 Girls/Reconstruir todo (borra los textos de ejemplo)", priority = 2)]
        public static void RebuildWithFreshSamples()
        {
            if (!EditorUtility.DisplayDialog("2 Girls",
                    "Esto borra la carpeta " + DataFolder + " (documentos, pistas y computadora de ejemplo) " +
                    "y la vuelve a crear con los textos originales. ¿Seguimos?", "Sí, reconstruir", "Cancelar"))
                return;

            if (AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.DeleteAsset(DataFolder);
            Build();
        }

        [MenuItem("2 Girls/Abrir escena de prototipo", priority = 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                if (EditorUtility.DisplayDialog("2 Girls", "Todavía no existe la escena. ¿La construyo?", "Sí", "No"))
                    Build();
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // ───────────────────────────── Ambiente ─────────────────────────────

        static Light SetupEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.055f, 0.075f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.035f);
            RenderSettings.fogDensity = 0.04f;

            var moon = new GameObject("Luna (luz direccional)").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.intensity = 0.08f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            return moon;
        }

        // ───────────────────────────── Sonido ─────────────────────────────

        /// <summary>
        /// Crea el SoundManager. El banco de sonidos arranca vacío: todo suena con los
        /// sonidos provisorios de PlaceholderSounds hasta que arrastres archivos reales.
        /// Vive fuera de Ejemplos para que "Reconstruir todo" no borre tus sonidos.
        /// </summary>
        static void BuildSound(Light moon)
        {
            EnsureFolder(Root + "/Data/Audio");
            var bank = LoadOrCreate<SoundBank>(Root + "/Data/Audio/BancoDeSonidos.asset", b =>
            {
                foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                    if (id != SoundId.None) b.sounds.Add(new SoundEntry { id = id, volume = 1f });
            });

            var manager = new GameObject("Sonido").AddComponent<SoundManager>();
            manager.Configure(bank, moon);
        }

        // ───────────────────────────── Casa ─────────────────────────────

        struct Opening
        {
            public float center, width, bottom, height;

            public static Opening Door(float c, float w = 0.9f) =>
                new Opening { center = c, width = w, bottom = 0f, height = DoorHeight };

            public static Opening Window(float c, float w = 1.2f) =>
                new Opening { center = c, width = w, bottom = 0.9f, height = 1.1f };

            public static Opening Arch(float c, float w) =>
                new Opening { center = c, width = w, bottom = 0f, height = 2.3f };
        }

        /// <summary>Referencias de la casa que después usan otros pasos del armado.</summary>
        class HouseRefs
        {
            public Light living, kitchen;
            public List<Light> all = new List<Light>();
            public DoorInteractable frontDoor, bedroomDoor, guestDoor;
            public LightSwitchInteractable breaker;
        }

        /*  Planta (metros, vista desde arriba, Z hacia el norte):

            z=10 ┌─────────┬──────┬────────┬────────┐
                 │Dormitor.│ Baño │Huéspedes│Escritor│
            z=6.4├──D──────┴──D───┴───D────┴───D────┤
                 │              Pasillo             D (puerta trasera → galpón)
            z=5  ├───D─────────────┬─────────D──────┤
                 │    Living      ARCO    Cocina    │
            z=0  └───D(entrada)────┴────────────────┘
                     Galería (z -3..0)
            x=0                  x=7              x=14        Galpón: x 18..24, z 2..8
        */
        static HouseRefs BuildHouse(Transform level)
        {
            var house = new GameObject("Casa").transform;
            house.SetParent(level, false);

            var wall = Mat("Pared", new Color(0.62f, 0.6f, 0.56f));
            var floor = Mat("Piso_Baldosa", new Color(0.45f, 0.38f, 0.32f));
            var ceiling = Mat("Techo", new Color(0.32f, 0.32f, 0.33f));
            var wood = Mat("Madera_Puerta", new Color(0.36f, 0.24f, 0.16f));
            var metal = Mat("Metal", new Color(0.6f, 0.6f, 0.62f));
            var ground = Mat("Tierra", new Color(0.1f, 0.11f, 0.08f));
            var deck = Mat("Galeria", new Color(0.3f, 0.22f, 0.16f));
            var concrete = Mat("Cemento", new Color(0.38f, 0.38f, 0.37f));

            // Terreno, piso y techo
            Static(Box(level, "Terreno", new Vector3(10f, -0.1f, 4f), new Vector3(80f, 0.1f, 80f), ground));
            Static(Box(house, "Piso", new Vector3(7f, -0.05f, 5f), new Vector3(14f, 0.1f, 10f), floor));
            Static(Box(house, "Techo", new Vector3(7f, WallHeight + 0.05f, 5f), new Vector3(14.2f, 0.1f, 10.2f), ceiling));

            // Paredes exteriores
            var walls = new GameObject("Paredes").transform;
            walls.SetParent(house, false);
            Wall(walls, "Sur", new Vector3(0, 0, 0), new Vector3(14, 0, 0), wall,
                Opening.Door(3.5f, 1.0f), Opening.Window(5.5f), Opening.Window(10.5f));
            Wall(walls, "Norte", new Vector3(0, 0, 10), new Vector3(14, 0, 10), wall,
                Opening.Window(2.25f), new Opening { center = 5.75f, width = 0.6f, bottom = 1.5f, height = 0.6f },
                Opening.Window(8.75f), Opening.Window(12.25f));
            Wall(walls, "Oeste", new Vector3(0, 0, 0), new Vector3(0, 0, 10), wall,
                Opening.Window(2.5f), Opening.Window(8.2f));
            Wall(walls, "Este", new Vector3(14, 0, 0), new Vector3(14, 0, 10), wall,
                Opening.Window(2.5f), Opening.Door(5.7f));

            // Paredes interiores
            Wall(walls, "Living-Cocina_Pasillo", new Vector3(0, 0, 5), new Vector3(14, 0, 5), wall,
                Opening.Door(3f), Opening.Door(11f));
            Wall(walls, "Living_Cocina", new Vector3(7, 0, 0), new Vector3(7, 0, 5), wall,
                Opening.Arch(2.5f, 2f));
            Wall(walls, "Pasillo_Cuartos", new Vector3(0, 0, 6.4f), new Vector3(14, 0, 6.4f), wall,
                Opening.Door(2.25f), Opening.Door(5.75f), Opening.Door(8.75f), Opening.Door(12.25f));
            Wall(walls, "Dormitorio_Baño", new Vector3(4.5f, 0, 6.4f), new Vector3(4.5f, 0, 10), wall);
            Wall(walls, "Baño_Huespedes", new Vector3(7f, 0, 6.4f), new Vector3(7f, 0, 10), wall);
            Wall(walls, "Huespedes_Escritorio", new Vector3(10.5f, 0, 6.4f), new Vector3(10.5f, 0, 10), wall);

            // Puertas
            var doors = new GameObject("Puertas").transform;
            doors.SetParent(house, false);
            var hl = new HouseRefs();
            hl.frontDoor = Door(doors, "Puerta_Entrada", new Vector3(0, 0, 0), new Vector3(14, 0, 0), 3.5f, 1.0f, wood, metal);
            Door(doors, "Puerta_Trasera", new Vector3(14, 0, 0), new Vector3(14, 0, 10), 5.7f, 0.9f, wood, metal);
            Door(doors, "Puerta_Living_Pasillo", new Vector3(0, 0, 5), new Vector3(14, 0, 5), 3f, 0.9f, wood, metal);
            Door(doors, "Puerta_Cocina_Pasillo", new Vector3(0, 0, 5), new Vector3(14, 0, 5), 11f, 0.9f, wood, metal);
            hl.bedroomDoor = Door(doors, "Puerta_Dormitorio", new Vector3(0, 0, 6.4f), new Vector3(14, 0, 6.4f), 2.25f, 0.9f, wood, metal);
            Door(doors, "Puerta_Baño", new Vector3(0, 0, 6.4f), new Vector3(14, 0, 6.4f), 5.75f, 0.9f, wood, metal);
            hl.guestDoor = Door(doors, "Puerta_Huespedes", new Vector3(0, 0, 6.4f), new Vector3(14, 0, 6.4f), 8.75f, 0.9f, wood, metal);
            Door(doors, "Puerta_Escritorio", new Vector3(0, 0, 6.4f), new Vector3(14, 0, 6.4f), 12.25f, 0.9f, wood, metal);

            // Galería
            var porch = new GameObject("Galeria").transform;
            porch.SetParent(level, false);
            Static(Box(porch, "Piso_Galeria", new Vector3(7f, -0.04f, -1.5f), new Vector3(14f, 0.1f, 3f), deck));
            Static(Box(porch, "Techo_Galeria", new Vector3(7f, WallHeight - 0.05f, -1.5f), new Vector3(14.2f, 0.1f, 3.2f), ceiling));
            foreach (float x in new[] { 0.15f, 7f, 13.85f })
                Static(Box(porch, "Poste", new Vector3(x, WallHeight * 0.5f - 0.05f, -2.85f), new Vector3(0.15f, WallHeight - 0.1f, 0.15f), deck));

            // Galpón
            var shed = new GameObject("Galpon").transform;
            shed.SetParent(level, false);
            Static(Box(shed, "Piso_Galpon", new Vector3(21f, -0.045f, 5f), new Vector3(6f, 0.1f, 6f), concrete));
            Static(Box(shed, "Techo_Galpon", new Vector3(21f, WallHeight + 0.05f, 5f), new Vector3(6.2f, 0.1f, 6.2f), metal));
            Wall(shed, "Galpon_Oeste", new Vector3(18, 0, 2), new Vector3(18, 0, 8), concrete, Opening.Arch(3.7f, 1.6f));
            Wall(shed, "Galpon_Este", new Vector3(24, 0, 2), new Vector3(24, 0, 8), concrete);
            Wall(shed, "Galpon_Sur", new Vector3(18, 0, 2), new Vector3(24, 0, 2), concrete);
            Wall(shed, "Galpon_Norte", new Vector3(18, 0, 8), new Vector3(24, 0, 8), concrete);

            // Luces (una cálida por ambiente, como pide el diseño)
            var warm = new Color(1f, 0.78f, 0.55f);
            var lightsRoot = new GameObject("Luces").transform;
            lightsRoot.SetParent(level, false);
            hl.living = PointLight(lightsRoot, "Luz_Living", new Vector3(3.5f, 2.4f, 2.5f), warm, 2.5f, 7f, true);
            hl.kitchen = PointLight(lightsRoot, "Luz_Cocina", new Vector3(10.5f, 2.4f, 2.5f), warm, 2.5f, 7f, true);
            hl.all.Add(hl.living);
            hl.all.Add(hl.kitchen);
            hl.all.Add(PointLight(lightsRoot, "Luz_Pasillo", new Vector3(7f, 2.4f, 5.7f), warm, 1.2f, 6f, false));
            hl.all.Add(PointLight(lightsRoot, "Luz_Dormitorio", new Vector3(2.25f, 2.4f, 8.2f), warm, 1.8f, 5f, true));
            hl.all.Add(PointLight(lightsRoot, "Luz_Baño", new Vector3(5.75f, 2.4f, 8.2f), new Color(0.9f, 0.95f, 1f), 1.5f, 4f, false));
            hl.all.Add(PointLight(lightsRoot, "Luz_Huespedes", new Vector3(8.75f, 2.4f, 8.2f), warm, 1.8f, 5f, true));
            hl.all.Add(PointLight(lightsRoot, "Luz_Escritorio", new Vector3(12.25f, 2.4f, 8.2f), warm, 1.8f, 5f, true));
            hl.all.Add(PointLight(lightsRoot, "Luz_Galeria", new Vector3(3.5f, 2.5f, -1.5f), warm, 0.8f, 4f, false));
            PointLight(lightsRoot, "Luz_Galpon", new Vector3(21f, 2.5f, 5f), new Color(0.8f, 0.9f, 1f), 1.5f, 6f, true);

            return hl;
        }

        static void BuildFurnitureAndProps(Transform level, Samples samples, HouseRefs lights)
        {
            var furniture = Mat("Mueble", new Color(0.5f, 0.42f, 0.35f));
            var fabric = Mat("Tela", new Color(0.3f, 0.33f, 0.4f));
            var white = Mat("Blanco", new Color(0.85f, 0.85f, 0.83f));
            var paper = Mat("Papel", new Color(0.92f, 0.9f, 0.85f));
            var postIt = Mat("PostIt", new Color(0.98f, 0.88f, 0.3f));
            var red = Mat("Rojo_Prueba", new Color(0.8f, 0.12f, 0.12f));
            var dark = Mat("Oscuro", new Color(0.05f, 0.05f, 0.06f));
            var screen = Mat("Pantalla", new Color(0.2f, 0.45f, 0.6f));
            var metal = Mat("Metal", new Color(0.6f, 0.6f, 0.62f));
            var car = Mat("Auto", new Color(0.25f, 0.3f, 0.35f));

            var props = new GameObject("Muebles").transform;
            props.SetParent(level, false);
            var interact = new GameObject("Interactuables").transform;
            interact.SetParent(level, false);

            // Living
            Static(Box(props, "Sillon", new Vector3(0.65f, 0.4f, 2.5f), new Vector3(0.9f, 0.8f, 2.2f), fabric));
            Static(Box(props, "Mesa_Ratona", new Vector3(2.0f, 0.25f, 2.5f), new Vector3(0.6f, 0.5f, 1.0f), furniture));
            Static(Box(props, "Mueble_Radio", new Vector3(5.5f, 0.4f, 4.55f), new Vector3(1.2f, 0.8f, 0.5f), furniture));
            Static(Box(props, "Pedestal", new Vector3(4.6f, 0.4f, 2.2f), new Vector3(0.5f, 0.8f, 0.5f), white));

            // El cubo rojo de prueba: abre una hoja en pantalla.
            var cube = Box(interact, "Cubo_Prueba_Hoja", new Vector3(4.6f, 0.95f, 2.2f), new Vector3(0.3f, 0.3f, 0.3f), red);
            cube.AddComponent<DocumentInteractable>().Configure(samples.testCube, "Leer la hoja de prueba");

            var radio = Box(interact, "Radio_AM", new Vector3(5.5f, 0.93f, 4.55f), new Vector3(0.45f, 0.26f, 0.2f), dark);
            radio.AddComponent<MessageInteractable>().Configure("Escuchar la radio",
                "<i>...gente de la zona que volvió distinta... las autoridades piden no abrir la puerta a...</i>  (estática)");

            var sw = Box(interact, "Interruptor_Living", new Vector3(2.6f, 1.25f, 0.12f), new Vector3(0.08f, 0.12f, 0.03f), white);
            sw.AddComponent<LightSwitchInteractable>().Configure(new[] { lights.living }, "Apagar la luz", "Prender la luz");

            // Post-it en la puerta de entrada (lado de adentro)
            var keyNote = Box(interact, "PostIt_Llave", new Vector3(2.75f, 1.45f, 0.115f), new Vector3(0.12f, 0.12f, 0.01f), postIt);
            keyNote.AddComponent<DocumentInteractable>().Configure(samples.postItKey, "Leer el post-it");

            // Cocina
            Static(Box(props, "Mesada", new Vector3(13.55f, 0.45f, 2.5f), new Vector3(0.7f, 0.9f, 3.0f), white));
            Static(Box(props, "Heladera", new Vector3(13.55f, 0.9f, 4.4f), new Vector3(0.7f, 1.8f, 0.7f), white));
            Static(Box(props, "Mesa_Cocina", new Vector3(10f, 0.375f, 2.5f), new Vector3(1.4f, 0.75f, 0.9f), furniture));
            Static(Box(props, "Silla_1", new Vector3(10f, 0.25f, 1.7f), new Vector3(0.45f, 0.5f, 0.45f), furniture));
            Static(Box(props, "Silla_2", new Vector3(10f, 0.25f, 3.3f), new Vector3(0.45f, 0.5f, 0.45f), furniture));

            var list = Box(interact, "Hoja_ListaDeCompras", new Vector3(10.1f, 0.755f, 2.4f), new Vector3(0.3f, 0.005f, 0.4f), paper);
            list.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            list.AddComponent<DocumentInteractable>().Configure(samples.shoppingList, "Leer la lista");

            var fridgeNote = Box(interact, "PostIt_Heladera", new Vector3(13.195f, 1.4f, 4.4f), new Vector3(0.01f, 0.12f, 0.12f), postIt);
            fridgeNote.AddComponent<DocumentInteractable>().Configure(samples.postItFridge, "Leer el post-it");

            var thermos = Box(interact, "Termo", new Vector3(9.6f, 0.875f, 2.7f), new Vector3(0.1f, 0.25f, 0.1f), metal);
            thermos.AddComponent<MessageInteractable>().Configure("Mirar el termo", "El termo todavía está tibio.");

            // Dormitorio
            Static(Box(props, "Cama_Dormitorio", new Vector3(2.0f, 0.3f, 8.8f), new Vector3(1.6f, 0.6f, 2.0f), fabric));
            Static(Box(props, "Mesa_De_Luz", new Vector3(3.3f, 0.3f, 9.5f), new Vector3(0.45f, 0.6f, 0.45f), furniture));

            // Baño
            Static(Box(props, "Bañera", new Vector3(5.75f, 0.3f, 9.4f), new Vector3(2.1f, 0.6f, 0.9f), white));
            Static(Box(props, "Lavatorio", new Vector3(6.6f, 0.45f, 7.3f), new Vector3(0.5f, 0.9f, 0.4f), white));
            var mirror = Box(interact, "Espejo", new Vector3(6.885f, 1.5f, 7.3f), new Vector3(0.02f, 0.6f, 0.5f), metal);
            mirror.AddComponent<MessageInteractable>().Configure("Mirarse al espejo", "Está empañado. Alguien se bañó hace poco.");

            // Cuarto de huéspedes
            Static(Box(props, "Cama_Huespedes", new Vector3(8.75f, 0.3f, 8.8f), new Vector3(1.2f, 0.6f, 2.0f), fabric));

            // Escritorio + computadora
            Static(Box(props, "Escritorio", new Vector3(12.25f, 0.375f, 9.45f), new Vector3(1.6f, 0.75f, 0.7f), furniture));
            Static(Box(props, "Silla_Escritorio", new Vector3(12.25f, 0.25f, 8.75f), new Vector3(0.45f, 0.5f, 0.45f), furniture));
            var computer = new GameObject("Computadora");
            computer.transform.SetParent(interact, false);
            Box(computer.transform, "Monitor", new Vector3(12.25f, 1.0f, 9.6f), new Vector3(0.6f, 0.4f, 0.05f), dark);
            Box(computer.transform, "Pantalla", new Vector3(12.25f, 1.0f, 9.57f), new Vector3(0.55f, 0.33f, 0.01f), screen);
            Box(computer.transform, "Pie", new Vector3(12.25f, 0.8f, 9.62f), new Vector3(0.08f, 0.1f, 0.08f), dark);
            Box(computer.transform, "Teclado", new Vector3(12.25f, 0.76f, 9.35f), new Vector3(0.45f, 0.02f, 0.15f), dark);
            computer.AddComponent<ComputerInteractable>().Configure(samples.computer, "Usar la computadora");

            // Galpón
            // Nota del vecino (la regla: "lo que se ve, lo sabe")
            var neighbourNote = Box(interact, "Nota_Vecino", new Vector3(23.86f, 1.3f, 6.5f), new Vector3(0.01f, 0.3f, 0.22f), paper);
            neighbourNote.AddComponent<DocumentInteractable>().Configure(samples.neighbourNote, "Leer la nota del vecino");

            var breaker = Box(interact, "Tablero_De_Luz", new Vector3(23.86f, 1.5f, 3f), new Vector3(0.06f, 0.4f, 0.3f), metal);
            lights.breaker = breaker.AddComponent<LightSwitchInteractable>();
            lights.breaker.Configure(lights.all.ToArray(), "Bajar la térmica", "Subir la térmica");

            // ── La tranquera y el auto de Sofía ──
            // Las dos dicen que lo dejaron acá por el barro, y las dos tienen llave: no decide nada solo.
            var tranquera = new GameObject("Tranquera").transform;
            tranquera.SetParent(level, false);
            for (int i = 0; i < 6; i++)
                Static(Box(tranquera, "Poste", new Vector3(17f + i * 1.6f, 0.6f, -12f), new Vector3(0.12f, 1.2f, 0.12f), furniture));
            Static(Box(tranquera, "Travesaño", new Vector3(21f, 1.0f, -12f), new Vector3(8f, 0.08f, 0.06f), furniture));

            var carBox = Box(interact, "Auto_Sofia", new Vector3(21f, 0.7f, -9f), new Vector3(1.8f, 1.4f, 4.0f), car);
            carBox.AddComponent<MessageInteractable>().Configure("Mirar el auto",
                "El auto de Sofía. El asiento del conductor está mojado y hay barro en las dos puertas.");
            var footprints = Box(interact, "Huellas", new Vector3(19.4f, 0.01f, -8.5f), new Vector3(0.8f, 0.02f, 1.6f), dark);
            footprints.AddComponent<MessageInteractable>().Configure("Mirar las huellas",
                "Huellas en el barro. Salen de las dos puertas del auto y van hacia la casa.");

            // Guantera (evidencia de un secreto: solo aparece si ese secreto salió en el sorteo)
            var glovebox = Box(interact, "Guantera", new Vector3(22.03f, 0.9f, -8.2f), new Vector3(0.04f, 0.2f, 0.4f), dark);
            var gloveMsg = glovebox.AddComponent<MessageInteractable>();
            gloveMsg.Configure("Revisar la guantera", "En la guantera está el anillo de Sofía.");
            gloveMsg.SetClue(samples.clueRing);
            glovebox.AddComponent<ClueAvailability>().Configure(samples.clueRing);

            // ── Datos de las pistas en capas ──
            // Calendario en la pared de la cocina
            var calendar = Box(interact, "Calendario", new Vector3(8.5f, 1.5f, 4.885f), new Vector3(0.35f, 0.45f, 0.01f), paper);
            calendar.AddComponent<DocumentInteractable>().Configure(samples.calendar, "Leer el calendario");
            calendar.AddComponent<ClueAvailability>().Configure(samples.calendar.clue);
            // La versión que la copia pudo haber tocado: en cada partida aparece una de las dos.
            var calendarForged = Box(interact, "Calendario_Tocado", new Vector3(8.5f, 1.5f, 4.885f), new Vector3(0.35f, 0.45f, 0.01f), paper);
            calendarForged.AddComponent<DocumentInteractable>().Configure(samples.calendarForged, "Leer el calendario");
            calendarForged.AddComponent<ClueAvailability>().Configure(samples.calendarForged.clue);

            // Ticket de hoy sobre la mesada
            var ticket = Box(interact, "Ticket", new Vector3(13.5f, 0.905f, 1.6f), new Vector3(0.08f, 0.005f, 0.15f), paper);
            ticket.AddComponent<DocumentInteractable>().Configure(samples.ticket, "Leer el ticket");

            // Las dos versiones del post-it del café: en cada partida aparece una sola
            var cafeA = Box(interact, "PostIt_Cafe_A", new Vector3(13.195f, 1.15f, 4.25f), new Vector3(0.01f, 0.12f, 0.12f), postIt);
            cafeA.AddComponent<DocumentInteractable>().Configure(samples.postItCoffeeHates, "Leer el post-it");
            cafeA.AddComponent<ClueAvailability>().Configure(samples.postItCoffeeHates.clue);
            var cafeB = Box(interact, "PostIt_Cafe_B", new Vector3(13.195f, 1.15f, 4.25f), new Vector3(0.01f, 0.12f, 0.12f), postIt);
            cafeB.AddComponent<DocumentInteractable>().Configure(samples.postItCoffeeLoves, "Leer el post-it");
            cafeB.AddComponent<ClueAvailability>().Configure(samples.postItCoffeeLoves.clue);

            // Celular del novio en la mesa de luz
            var phone = Box(interact, "Celular", new Vector3(3.3f, 0.61f, 9.5f), new Vector3(0.08f, 0.01f, 0.15f), dark);
            phone.AddComponent<DocumentInteractable>().Configure(samples.phone, "Revisar el celular");
            phone.AddComponent<ClueAvailability>().Configure(samples.phone.clue);
        }

        // ───────────────────────────── Jugador ─────────────────────────────

        static FirstPersonController BuildPlayer(Vector3 position, float yaw, out Flashlight flashlight)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.04f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0f, 1.63f, 0f);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(pivot, false);
            var cam = camGO.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
            camGO.AddComponent<AudioListener>();

            // Linterna (F). Se prende sola en el apagón.
            var spotGO = new GameObject("Linterna");
            spotGO.transform.SetParent(camGO.transform, false);
            spotGO.transform.localPosition = new Vector3(0.15f, -0.15f, 0.1f);
            var spot = spotGO.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.95f, 0.85f);
            spot.intensity = 3f;
            spot.range = 14f;
            spot.spotAngle = 50f;
            spot.shadows = LightShadows.Soft;
            spot.enabled = false;
            flashlight = camGO.AddComponent<Flashlight>();
            flashlight.Configure(spot);

            var controller = player.AddComponent<FirstPersonController>();
            controller.Configure(pivot, cam);
            player.AddComponent<PlayerInteractor>().Configure(cam);
            return controller;
        }

        // ───────────────────────────── La noche ─────────────────────────────

        static void BuildNight(Transform level, Samples samples, HouseRefs house, FirstPersonController player, Flashlight flashlight)
        {
            var night = new GameObject("Noche").transform;
            night.SetParent(level, false);

            // Las dos Sofías: el mismo modelo low poly, con distinta ropa. El director las mueve según la escena.
            var buzo = SofiaBody(night, "Sofia_BuzoGris", new Vector3(12f, 0.85f, 1.2f), SofiaId.BuzoGris, GirlLook.BuzoGris());
            var manta = SofiaBody(night, "Sofia_Manta", new Vector3(3.5f, 0.85f, -1.3f), SofiaId.Manta, GirlLook.Manta());

            // Puntos donde se paran en cada momento (se pueden mover en el editor).
            var points = new GameObject("Puntos").transform;
            points.SetParent(night, false);
            var arrival = Point(points, "Sofia_BuzoGris_Cocina", new Vector3(12f, 0.85f, 1.2f), 270f);
            var door = Point(points, "Sofia_Manta_Galeria", new Vector3(3.5f, 0.85f, -1.3f), 0f);
            var buzoRoom = Point(points, "Sofia_BuzoGris_Dormitorio", new Vector3(1.4f, 0.85f, 7.3f), 180f);
            var mantaRoom = Point(points, "Sofia_Manta_Huespedes", new Vector3(9.6f, 0.85f, 7.3f), 180f);
            var afterConfront = Point(points, "Jugador_Pasillo", new Vector3(7f, 0.05f, 5.7f), 0f);
            var outside = new[]
            {
                Point(points, "Afuera_Cocina", new Vector3(10.5f, 0.85f, 3.9f), 180f),
                Point(points, "Afuera_BañoEspejo", new Vector3(6.2f, 0.85f, 7.3f), 90f),
                Point(points, "Afuera_Living", new Vector3(1.6f, 0.85f, 4.2f), 90f),
            };

            var director = new GameObject("NightDirector").AddComponent<NightDirector>();
            director.transform.SetParent(night, false);
            director.Configure(samples.nightConfig, buzo, manta, player, flashlight,
                arrival, door, buzoRoom, mantaRoom, afterConfront, outside,
                house.frontDoor, house.bedroomDoor, house.guestDoor, house.breaker);
        }

        static Transform Point(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        // ───────────────────────────── UI ─────────────────────────────

        static void BuildUI()
        {
            var canvasGO = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.layer = UIFactory.UILayer;
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<UIRoot>();
            var root = canvasGO.transform;

            BuildHud(root);
            BuildDocumentViewer(root);
            BuildComputerScreen(root);

            // Estas pantallas arman su propia UI por código al empezar (ver cada script).
            // El orden importa: lo que se crea después se dibuja encima.
            ScreenHost<NightHUD>(root, "NightHUD");
            ScreenHost<DialogueScreen>(root, "DialogueScreen");
            ScreenHost<DecisionScreen>(root, "DecisionScreen");
            ScreenHost<EndingScreen>(root, "EndingScreen");
            ScreenHost<NotebookUI>(root, "Libreta");
            ScreenHost<ScreenFader>(root, "Fundido");
        }

        static void ScreenHost<T>(Transform root, string name) where T : Component
        {
            var rt = UIFactory.Stretch(UIFactory.Rect(name, root));
            rt.gameObject.AddComponent<T>();
        }

        static void BuildHud(Transform root)
        {
            var hud = UIFactory.Stretch(UIFactory.Rect("HUD", root));

            var crosshair = UIFactory.Image("Mira", hud, new Color(1f, 1f, 1f, 0.75f));
            UIFactory.Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), Vector2.zero);
            crosshair.raycastTarget = false;

            var promptRoot = UIFactory.Rect("Texto_Interaccion", hud);
            UIFactory.Place(promptRoot, new Vector2(0.5f, 0.5f), new Vector2(900f, 50f), new Vector2(0f, -70f));
            var promptGroup = UIFactory.Group(promptRoot.gameObject);
            promptGroup.blocksRaycasts = false;
            var promptText = UIFactory.Text("Texto", promptRoot, "", 28, new Color(0.95f, 0.93f, 0.88f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(promptText.rectTransform);
            promptText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);

            hud.gameObject.AddComponent<InteractionPromptUI>().Configure(crosshair.rectTransform, promptText, promptGroup);

            var msgRoot = UIFactory.Rect("Mensaje", hud);
            UIFactory.Place(msgRoot, new Vector2(0.5f, 0f), new Vector2(1300f, 90f), new Vector2(0f, 110f));
            var msgGroup = UIFactory.Group(msgRoot.gameObject);
            msgGroup.blocksRaycasts = false;
            var msgText = UIFactory.Text("Texto", msgRoot, "", 30, new Color(0.95f, 0.93f, 0.88f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(msgText.rectTransform);
            msgText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            msgRoot.gameObject.AddComponent<ScreenMessage>().Configure(msgText, msgGroup);
        }

        static void BuildDocumentViewer(Transform root)
        {
            var viewer = UIFactory.Stretch(UIFactory.Rect("DocumentViewer", root));

            var panel = UIFactory.Stretch(UIFactory.Rect("Panel", viewer));
            UIFactory.Group(panel.gameObject);
            var dim = UIFactory.Image("Fondo", panel, new Color(0f, 0f, 0f, 0.72f));
            UIFactory.Stretch(dim.rectTransform);

            var paper = UIFactory.Image("Papel", panel, new Color(0.93f, 0.91f, 0.85f));
            UIFactory.Place(paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760f, 940f), new Vector2(0f, 20f));
            paper.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(8f, -8f);

            var ink = new Color(0.15f, 0.13f, 0.12f);
            var title = UIFactory.Text("Titulo", paper.transform, "Título", 40, ink, TextAnchor.UpperLeft, FontStyle.Bold);
            UIFactory.Stretch(title.rectTransform, 60f, 0f, 60f, 50f);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.sizeDelta = new Vector2(-120f, 60f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -50f);

            var body = UIFactory.Text("Cuerpo", paper.transform, "", 30, ink);
            UIFactory.Stretch(body.rectTransform, 60f, 60f, 60f, 140f);

            var hint = UIFactory.Text("Ayuda", panel, "E / Esc  para cerrar", 22, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(600f, 40f), new Vector2(0f, 30f));

            var anim = panel.gameObject.AddComponent<UIPanelAnimator>();
            anim.Configure(paper.rectTransform, new Vector2(0f, -500f), 0.95f, 6f, 0.4f);

            viewer.gameObject.AddComponent<DocumentViewer>().Configure(anim, paper, title, body);
        }

        static void BuildComputerScreen(Transform root)
        {
            var host = UIFactory.Stretch(UIFactory.Rect("ComputerScreen", root));

            var panel = UIFactory.Stretch(UIFactory.Rect("Panel", host));
            UIFactory.Group(panel.gameObject);
            var dim = UIFactory.Image("Fondo", panel, new Color(0f, 0f, 0f, 0.9f));
            UIFactory.Stretch(dim.rectTransform);

            var monitor = UIFactory.Image("Monitor", panel, new Color(0.07f, 0.07f, 0.08f));
            UIFactory.Place(monitor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1520f, 900f), Vector2.zero);

            var screen = UIFactory.Image("Pantalla", monitor.transform, new Color(0.16f, 0.27f, 0.33f));
            UIFactory.Stretch(screen.rectTransform, 30f, 30f, 30f, 30f);

            // Barra superior
            var bar = UIFactory.Image("Barra", screen.transform, new Color(0f, 0f, 0f, 0.45f));
            var barRt = bar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 52f);
            barRt.anchoredPosition = Vector2.zero;

            var header = UIFactory.Text("Titulo", bar.transform, "Escritorio", 24, Color.white, TextAnchor.MiddleLeft);
            UIFactory.Stretch(header.rectTransform, 20f, 0f, 400f, 0f);
            var clock = UIFactory.Text("Hora", bar.transform, "23:47", 24, Color.white, TextAnchor.MiddleRight);
            UIFactory.Stretch(clock.rectTransform, 400f, 0f, 220f, 0f);
            var power = UIFactory.Button("Apagar", bar.transform, "Apagar (Esc)", new Color(0.55f, 0.15f, 0.15f), Color.white, 20);
            UIFactory.Place((RectTransform)power.transform, new Vector2(1f, 0.5f), new Vector2(180f, 40f), new Vector2(-8f, 0f));

            // Íconos de apps
            var icons = UIFactory.Rect("Iconos", screen.transform);
            icons.anchorMin = new Vector2(0f, 1f);
            icons.anchorMax = new Vector2(0f, 1f);
            icons.pivot = new Vector2(0f, 1f);
            icons.sizeDelta = new Vector2(160f, 720f);
            icons.anchoredPosition = new Vector2(24f, -76f);
            var grid = icons.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150f, 110f);
            grid.spacing = new Vector2(0f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 1;

            // Ventana de app
            var window = UIFactory.Image("Ventana", screen.transform, new Color(0.93f, 0.93f, 0.91f));
            UIFactory.Stretch(window.rectTransform, 210f, 24f, 24f, 76f);

            var titleBar = UIFactory.Image("BarraTitulo", window.transform, new Color(0.2f, 0.2f, 0.25f));
            var tbRt = titleBar.rectTransform;
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.sizeDelta = new Vector2(0f, 46f);
            tbRt.anchoredPosition = Vector2.zero;
            var windowTitle = UIFactory.Text("Titulo", titleBar.transform, "App", 24, Color.white, TextAnchor.MiddleLeft);
            UIFactory.Stretch(windowTitle.rectTransform, 16f, 0f, 60f, 0f);
            var closeBtn = UIFactory.Button("Cerrar", titleBar.transform, "X", new Color(0.55f, 0.15f, 0.15f), Color.white, 22);
            UIFactory.Place((RectTransform)closeBtn.transform, new Vector2(1f, 0.5f), new Vector2(46f, 46f), Vector2.zero);

            var listBg = UIFactory.Image("Lista", window.transform, new Color(0.84f, 0.84f, 0.82f));
            var listRt = listBg.rectTransform;
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(0f, 1f);
            listRt.pivot = new Vector2(0f, 0.5f);
            listRt.offsetMin = new Vector2(0f, 0f);
            listRt.offsetMax = new Vector2(360f, -46f);
            var vlg = listBg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var body = UIFactory.Text("Contenido", window.transform, "", 26, new Color(0.1f, 0.1f, 0.12f));
            UIFactory.Stretch(body.rectTransform, 390f, 24f, 30f, 76f);

            var photoRt = UIFactory.Rect("Foto", window.transform);
            photoRt.anchorMin = new Vector2(0f, 1f);
            photoRt.anchorMax = new Vector2(0f, 1f);
            photoRt.pivot = new Vector2(0f, 1f);
            photoRt.anchoredPosition = new Vector2(390f, -66f);
            photoRt.sizeDelta = new Vector2(330f, 330f);
            var photo = photoRt.gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            photoRt.gameObject.SetActive(false);

            // Pantalla de arranque (animación al prender)
            var boot = UIFactory.Image("Arranque", screen.transform, Color.black);
            UIFactory.Stretch(boot.rectTransform);
            var bootGroup = UIFactory.Group(boot.gameObject);
            var bootText = UIFactory.Text("Texto", boot.transform, "Iniciando...", 30, new Color(0.7f, 0.7f, 0.7f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(bootText.rectTransform);

            var anim = panel.gameObject.AddComponent<UIPanelAnimator>();
            anim.Configure(monitor.rectTransform, Vector2.zero, 0.85f, 0f, 0.35f);

            host.gameObject.AddComponent<ComputerScreen>().Configure(anim, header, clock, power, icons,
                window.gameObject, windowTitle, closeBtn, listRt, body, bootGroup, photo);
        }

        // ───────────────────────────── Helpers de construcción ─────────────────────────────

        static void Wall(Transform parent, string name, Vector3 a, Vector3 b, Material mat, params Opening[] openings)
        {
            var root = new GameObject("Pared_" + name).transform;
            root.SetParent(parent, false);

            Vector3 dir = (b - a).normalized;
            float length = Vector3.Distance(a, b);
            Quaternion rot = Quaternion.FromToRotation(Vector3.right, dir);

            // Extendemos media pared en cada punta para que las esquinas cierren.
            Vector3 start = a - dir * (WallThickness * 0.5f);
            float total = length + WallThickness;
            float shift = WallThickness * 0.5f;

            float cursor = 0f;
            foreach (var o in openings.OrderBy(op => op.center))
            {
                float s = o.center + shift - o.width * 0.5f;
                float e = o.center + shift + o.width * 0.5f;
                if (s > cursor) Segment(root, start, dir, rot, cursor, s, 0f, WallHeight, mat);
                if (o.bottom > 0f) Segment(root, start, dir, rot, s, e, 0f, o.bottom, mat);
                float top = o.bottom + o.height;
                if (top < WallHeight) Segment(root, start, dir, rot, s, e, top, WallHeight, mat);
                cursor = Mathf.Max(cursor, e);
            }
            if (cursor < total) Segment(root, start, dir, rot, cursor, total, 0f, WallHeight, mat);
        }

        static void Segment(Transform parent, Vector3 start, Vector3 dir, Quaternion rot, float from, float to, float y0, float y1, Material mat)
        {
            float len = to - from;
            float h = y1 - y0;
            if (len <= 0.001f || h <= 0.001f) return;
            Vector3 pos = start + dir * ((from + to) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
            var go = Box(parent, "Pieza", pos, new Vector3(len, h, WallThickness), mat);
            go.transform.localRotation = rot;
            Static(go);
        }

        static DoorInteractable Door(Transform parent, string name, Vector3 a, Vector3 b, float center, float width, Material wood, Material metal)
        {
            Vector3 dir = (b - a).normalized;
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = a + dir * (center - width * 0.5f);
            pivot.transform.localRotation = Quaternion.FromToRotation(Vector3.right, dir);

            Box(pivot.transform, "Hoja", new Vector3(width * 0.5f, DoorHeight * 0.5f, 0f),
                new Vector3(width - 0.02f, DoorHeight - 0.02f, 0.05f), wood);
            Box(pivot.transform, "Picaporte", new Vector3(width - 0.12f, 1.0f, 0f), new Vector3(0.05f, 0.05f, 0.14f), metal);

            var door = pivot.AddComponent<DoorInteractable>();
            door.Configure(false);
            return door;
        }

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Capsule(Transform parent, string name, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Static(GameObject go)
        {
            go.isStatic = true;
            return go;
        }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        // ───────────────────────────── Assets ─────────────────────────────

        static Material Mat(string name, Color color)
        {
            if (materials.TryGetValue(name, out var cached)) return cached;

            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (shader == null) shader = Shader.Find("Standard");

            string path = MaterialsFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
            EditorUtility.SetDirty(mat);

            materials[name] = mat;
            return mat;
        }

        static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
