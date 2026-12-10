using System.Collections.Generic;
using TwoGirls.Characters;
using TwoGirls.Data;
using TwoGirls.Night;
using UnityEditor;
using UnityEngine;

namespace TwoGirls.EditorTools
{
    /// <summary>Colores y ropa de una figura. Sofía usa siempre el mismo cuerpo; cambia la ropa.</summary>
    public struct GirlLook
    {
        public string name;
        public Color skin, hair, top, pants, shoes;
        public bool hood, blanket, shortSleeves, longHair;
        public Color blanketColor;

        public static GirlLook BuzoGris() => new GirlLook
        {
            name = "BuzoGris", skin = new Color(0.87f, 0.69f, 0.57f), hair = new Color(0.2f, 0.13f, 0.09f),
            top = new Color(0.55f, 0.55f, 0.57f), pants = new Color(0.16f, 0.2f, 0.32f), shoes = new Color(0.9f, 0.9f, 0.9f),
            hood = true, longHair = true
        };

        public static GirlLook Manta() => new GirlLook
        {
            name = "Manta", skin = new Color(0.87f, 0.69f, 0.57f), hair = new Color(0.2f, 0.13f, 0.09f),
            top = new Color(0.25f, 0.25f, 0.28f), pants = new Color(0.16f, 0.2f, 0.32f), shoes = new Color(0.35f, 0.22f, 0.15f),
            blanket = true, blanketColor = new Color(0.5f, 0.2f, 0.18f), longHair = true
        };

        /// <summary>Sofía en verano (fotos de Mar del Plata).</summary>
        public static GirlLook Verano() => new GirlLook
        {
            name = "Verano", skin = new Color(0.9f, 0.7f, 0.56f), hair = new Color(0.2f, 0.13f, 0.09f),
            top = new Color(0.95f, 0.95f, 0.92f), pants = new Color(0.35f, 0.5f, 0.75f), shoes = new Color(0.85f, 0.75f, 0.6f),
            shortSleeves = true, longHair = true
        };

        public static GirlLook Amiga(Color top, Color hair, bool longHair) => new GirlLook
        {
            name = "Amiga_" + ColorUtility.ToHtmlStringRGB(top), skin = new Color(0.8f, 0.62f, 0.5f), hair = hair,
            top = top, pants = new Color(0.85f, 0.8f, 0.65f), shoes = new Color(0.3f, 0.3f, 0.3f),
            shortSleeves = true, longHair = longHair
        };
    }

    /// <summary>
    /// Modelo low poly de Sofía, hecho por código: piernas, torso, brazos y cabeza "torneados"
    /// (un perfil que gira alrededor de un eje, con pocas caras para que se vea facetado).
    /// Los meshes se guardan en Assets/_Game/Data/Modelos. Cuando tengas un modelo de verdad,
    /// reemplazá el hijo "Modelo" de cada Sofía y conectá las vendas en SofiaLook.
    /// La figura mira hacia +Z y tiene los pies en y = 0. Su mano izquierda está en -X.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string ModelsFolder = Root + "/Data/Modelos";
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        /// <summary>Partes del modelo que después se mueven (brazos, para las fotos).</summary>
        public class GirlRig
        {
            public Transform root, leftArm, rightArm;
            public GameObject leftBandage, rightBandage, scratch, phone;
        }

        /// <summary>Una Sofía jugable: collider para hablarle + modelo + SofiaLook (vendas según la partida).</summary>
        static SofiaCharacter SofiaBody(Transform parent, string name, Vector3 pos, SofiaId id, GirlLook look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 1.7f;
            col.radius = 0.25f;

            var rig = BuildGirl(go.transform, look);
            rig.root.localPosition = new Vector3(0f, -0.85f, 0f); // el centro del collider está a media altura

            go.AddComponent<SofiaLook>().Configure(id, rig.leftBandage, rig.rightBandage, rig.scratch);
            var sofia = go.AddComponent<SofiaCharacter>();
            sofia.Configure(id);
            return sofia;
        }

        public static GirlRig BuildGirl(Transform parent, GirlLook look)
        {
            var rig = new GirlRig();
            var root = new GameObject("Modelo").transform;
            root.SetParent(parent, false);
            rig.root = root;

            var skin = Mat("Piel_" + look.name, look.skin);
            var hair = Mat("Pelo_" + look.name, look.hair);
            var top = Mat("Ropa_" + look.name, look.top);
            var pants = Mat("Pantalon_" + look.name, look.pants);
            var shoes = Mat("Zapatillas_" + look.name, look.shoes);
            var white = Mat("Venda", new Color(0.95f, 0.95f, 0.92f));
            var red = Mat("Raspon", new Color(0.6f, 0.15f, 0.12f));
            var dark = Mat("Ojos", new Color(0.06f, 0.05f, 0.05f));

            // Piernas y zapatillas
            var leg = GetMesh("Pierna", () => Lathe(new[] { V(0.06f, 0.045f), V(0.1f, 0.05f), V(0.45f, 0.055f), V(0.5f, 0.058f), V(0.8f, 0.085f), V(0.88f, 0.09f) }, 6));
            Part(root, "Pierna_Izq", leg, pants, new Vector3(-0.085f, 0f, 0f));
            Part(root, "Pierna_Der", leg, pants, new Vector3(0.085f, 0f, 0f));
            Cube(root, "Zapatilla_Izq", shoes, new Vector3(-0.085f, 0.035f, 0.03f), new Vector3(0.1f, 0.07f, 0.22f));
            Cube(root, "Zapatilla_Der", shoes, new Vector3(0.085f, 0.035f, 0.03f), new Vector3(0.1f, 0.07f, 0.22f));

            // Torso (aplastado adelante-atrás) y cuello
            var torso = GetMesh("Torso", () => Lathe(new[] { V(0.8f, 0.165f), V(0.9f, 0.172f), V(1.0f, 0.14f), V(1.08f, 0.13f), V(1.2f, 0.155f),
                V(1.3f, 0.165f), V(1.38f, 0.15f), V(1.43f, 0.09f), V(1.45f, 0f) }, 8, 0.62f));
            Part(root, "Torso", torso, top, Vector3.zero);
            var neck = GetMesh("Cuello", () => Lathe(new[] { V(1.4f, 0.045f), V(1.5f, 0.042f) }, 6));
            Part(root, "Cuello", neck, skin, Vector3.zero);

            // Cabeza, cara y pelo
            var head = GetMesh("Cabeza", () => Lathe(new[] { V(1.47f, 0f), V(1.5f, 0.055f), V(1.55f, 0.085f), V(1.61f, 0.098f), V(1.67f, 0.095f),
                V(1.72f, 0.075f), V(1.755f, 0.04f), V(1.77f, 0f) }, 8, 1.05f));
            Part(root, "Cabeza", head, skin, new Vector3(0f, 0f, 0.01f));
            Cube(root, "Ojo_Izq", dark, new Vector3(-0.034f, 1.625f, 0.106f), new Vector3(0.026f, 0.014f, 0.006f));
            Cube(root, "Ojo_Der", dark, new Vector3(0.034f, 1.625f, 0.106f), new Vector3(0.026f, 0.014f, 0.006f));
            Cube(root, "Ceja_Izq", hair, new Vector3(-0.034f, 1.648f, 0.104f), new Vector3(0.032f, 0.007f, 0.006f));
            Cube(root, "Ceja_Der", hair, new Vector3(0.034f, 1.648f, 0.104f), new Vector3(0.032f, 0.007f, 0.006f));
            Cube(root, "Nariz", skin, new Vector3(0f, 1.6f, 0.108f), new Vector3(0.018f, 0.03f, 0.02f));
            Cube(root, "Boca", red, new Vector3(0f, 1.565f, 0.094f), new Vector3(0.036f, 0.008f, 0.006f));
            rig.scratch = Cube(root, "Raspon_Mejilla", red, new Vector3(0.062f, 1.595f, 0.088f), new Vector3(0.004f, 0.012f, 0.035f));
            rig.scratch.transform.localRotation = Quaternion.Euler(0f, 40f, 25f);
            rig.scratch.SetActive(false);

            var cap = GetMesh("Pelo_Arriba", () => Lathe(new[] { V(1.665f, 0.106f), V(1.73f, 0.097f), V(1.775f, 0.062f), V(1.797f, 0f) }, 8, 1.05f));
            Part(root, "Pelo_Arriba", cap, hair, new Vector3(0f, 0f, 0.01f));
            var back = look.longHair
                ? GetMesh("Pelo_Largo", () => Lathe(new[] { V(1.22f, 0.07f), V(1.32f, 0.1f), V(1.48f, 0.116f), V(1.6f, 0.114f), V(1.7f, 0.107f) }, 8, 1.05f, 65f, 295f, true))
                : GetMesh("Pelo_Corto", () => Lathe(new[] { V(1.5f, 0.1f), V(1.6f, 0.114f), V(1.7f, 0.107f) }, 8, 1.05f, 80f, 280f, true));
            Part(root, "Pelo_Atras", back, hair, new Vector3(0f, 0f, 0.005f));

            // Ropa extra
            if (look.hood)
            {
                var hood = GetMesh("Capucha", () => Lathe(new[] { V(1.34f, 0.15f), V(1.42f, 0.16f), V(1.5f, 0.11f) }, 8, 0.9f, 110f, 250f, true));
                Part(root, "Capucha", hood, top, new Vector3(0f, 0f, -0.04f));
            }
            if (look.blanket)
            {
                var plaid = Mat("Manta_" + look.name, look.blanketColor);
                var blanket = GetMesh("Manta", () => Lathe(new[] { V(1.47f, 0.1f), V(1.42f, 0.22f), V(1.2f, 0.26f), V(0.9f, 0.29f), V(0.55f, 0.31f) }, 8, 0.8f, 28f, 332f, true));
                Part(root, "Manta", blanket, plaid, Vector3.zero);
            }

            // Brazos: el pivote está en el hombro, para poder rotarlos.
            rig.leftArm = Arm(root, "Brazo_Izq", -1f, look, top, skin, white, out rig.leftBandage);
            rig.rightArm = Arm(root, "Brazo_Der", 1f, look, top, skin, white, out rig.rightBandage);
            return rig;
        }

        static Transform Arm(Transform root, string name, float side, GirlLook look, Material sleeveMat, Material skin, Material white, out GameObject bandage)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0.19f * side, 1.37f, 0f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, 8f * side);

            if (look.shortSleeves)
            {
                Part(pivot, "Manga", GetMesh("Manga_Corta", () => Lathe(new[] { V(0f, 0.05f), V(-0.05f, 0.052f), V(-0.2f, 0.047f) }, 6)), sleeveMat, Vector3.zero);
                Part(pivot, "Brazo", GetMesh("Brazo_Piel", () => Lathe(new[] { V(-0.2f, 0.04f), V(-0.3f, 0.038f), V(-0.52f, 0.031f) }, 6)), skin, Vector3.zero);
            }
            else
            {
                Part(pivot, "Manga", GetMesh("Manga_Larga", () => Lathe(new[] { V(0f, 0.048f), V(-0.05f, 0.05f), V(-0.28f, 0.042f), V(-0.5f, 0.036f), V(-0.52f, 0.034f) }, 6)), sleeveMat, Vector3.zero);
            }
            Part(pivot, "Mano", GetMesh("Mano", () => Lathe(new[] { V(-0.5f, 0.028f), V(-0.56f, 0.036f), V(-0.62f, 0.031f), V(-0.66f, 0f) }, 6, 0.6f)), skin, Vector3.zero);

            bandage = Part(pivot, "Venda", GetMesh("Venda", () => Lathe(new[] { V(-0.53f, 0.041f), V(-0.6f, 0.043f) }, 6, 0.65f)), white, Vector3.zero);
            bandage.SetActive(false);
            return pivot;
        }

        // ───────────── Construcción de meshes ─────────────

        static Vector2 V(float y, float radius) => new Vector2(y, radius);

        /// <summary>
        /// Gira un perfil (altura, radio) alrededor del eje Y. "depth" aplasta adelante-atrás.
        /// Con un arco menor a 360° queda abierto (pelo, capucha, manta); "doubleSided" lo hace visible de los dos lados.
        /// Cada cara tiene sus propios vértices: así se ve facetado, estilo low poly.
        /// </summary>
        static Mesh Lathe(Vector2[] profile, int sides, float depth = 1f, float arcFrom = 0f, float arcTo = 360f, bool doubleSided = false)
        {
            bool full = Mathf.Approximately(arcTo - arcFrom, 360f);
            // Con el giro completo corremos medio paso para que quede una cara plana mirando adelante (la cara de Sofía).
            float offset = full ? 180f / sides : 0f;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3 RingPoint(Vector2 p, int i)
            {
                float a = (arcFrom + offset + (arcTo - arcFrom) * i / sides) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * p.y, p.x, Mathf.Cos(a) * p.y * depth);
            }

            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, outward) < 0f) { var t = b; b = c; c = t; }
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                if (doubleSided)
                {
                    verts.Add(a); verts.Add(c); verts.Add(b);
                    tris.Add(i + 3); tris.Add(i + 4); tris.Add(i + 5);
                }
            }

            for (int r = 0; r < profile.Length - 1; r++)
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 p00 = RingPoint(profile[r], i), p01 = RingPoint(profile[r], i + 1);
                    Vector3 p10 = RingPoint(profile[r + 1], i), p11 = RingPoint(profile[r + 1], i + 1);
                    Vector3 center = (p00 + p01 + p10 + p11) * 0.25f;
                    Vector3 outward = new Vector3(center.x, 0f, center.z / Mathf.Max(0.01f, depth * depth));
                    if (outward.sqrMagnitude < 1e-6f) outward = Vector3.up;
                    // Si un borde termina en punta (radio 0), la cara es un solo triángulo.
                    if (profile[r].y > 0.0001f) Tri(p00, p01, p11, outward);
                    if (profile[r + 1].y > 0.0001f) Tri(p00, p11, p10, outward);
                }
            }

            // Tapas (solo si el giro es completo y el perfil no cierra en punta)
            if (full)
            {
                Cap(profile[0], false);
                Cap(profile[profile.Length - 1], true);
            }

            void Cap(Vector2 p, bool top)
            {
                if (p.y <= 0.0001f) return;
                var c = new Vector3(0f, p.x, 0f);
                for (int i = 0; i < sides; i++)
                    Tri(c, RingPoint(p, i), RingPoint(p, i + 1), top ? Vector3.up : Vector3.down);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Crea el mesh una vez por construcción y lo guarda como asset (así la escena lo puede usar).</summary>
        static Mesh GetMesh(string name, System.Func<Mesh> make)
        {
            if (meshes.TryGetValue(name, out var cached) && cached != null) return cached;
            EnsureFolder(ModelsFolder);
            string path = $"{ModelsFolder}/{name}.asset";
            var mesh = make();
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            meshes[name] = mesh;
            return mesh;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Cube(Transform parent, string name, Material mat, Vector3 localPos, Vector3 size)
        {
            var go = Box(parent, name, localPos, size, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
