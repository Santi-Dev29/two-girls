using System.IO;
using TwoGirls.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoGirls.EditorTools
{
    /// <summary>
    /// "Saca" las fotos de la computadora con el modelo de Sofía: arma un mini set en una escena aparte,
    /// pone una cámara, la renderiza a una textura y la guarda como PNG en Data/Ejemplos/Fotos.
    /// Si por algo no se puede renderizar (sale negra), usa los dibujos de PlaceholderPhotos.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Selfie en el espejo del baño. Es un reflejo: la venda se ve en la mano DERECHA aunque la cicatriz real es de la izquierda.</summary>
        static Texture2D PhotoSelfie() => RenderPhoto("Foto_Selfie", 320, 400, new Color(0.62f, 0.7f, 0.72f), (set, cam) =>
        {
            var tile = Mat("Foto_Azulejos", new Color(0.62f, 0.7f, 0.72f));
            var grout = Mat("Foto_Junta", new Color(0.5f, 0.58f, 0.6f));
            Cube(set, "Pared", tile, new Vector3(0f, 1.4f, -0.6f), new Vector3(3f, 3f, 0.05f));
            for (int i = -4; i <= 4; i++)
            {
                Cube(set, "Junta_V", grout, new Vector3(i * 0.2f, 1.4f, -0.57f), new Vector3(0.01f, 3f, 0.01f));
                Cube(set, "Junta_H", grout, new Vector3(0f, 1.4f + i * 0.2f, -0.57f), new Vector3(3f, 0.01f, 0.01f));
            }

            var rig = BuildGirl(set, GirlLook.BuzoGris());
            rig.rightBandage.SetActive(true);
            // Mano izquierda (en -X) arriba con el celular; la derecha, vendada, mostrando la palma.
            rig.leftArm.localRotation = Quaternion.Euler(-95f, 0f, -30f);
            rig.rightArm.localRotation = Quaternion.Euler(-70f, 0f, 35f);
            var phone = Cube(rig.leftArm, "Celular", Mat("Foto_Celular", new Color(0.08f, 0.08f, 0.1f)),
                new Vector3(0f, -0.64f, 0.03f), new Vector3(0.08f, 0.15f, 0.012f));
            phone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            cam.transform.position = new Vector3(0.05f, 1.5f, 1.25f);
            cam.transform.LookAt(new Vector3(0f, 1.45f, 0f));
            cam.fieldOfView = 45f;
        });

        /// <summary>Mar del Plata: tres amigos en la playa. Sofía en el medio, agarrándose el brazo (ya estaban peleados).</summary>
        static Texture2D PhotoBeach() => RenderPhoto("Foto_MarDelPlata", 480, 320, new Color(0.5f, 0.72f, 0.95f), (set, cam) =>
        {
            Cube(set, "Arena", Mat("Foto_Arena", new Color(0.9f, 0.82f, 0.6f)), new Vector3(0f, -0.05f, 0f), new Vector3(40f, 0.1f, 14f));
            Cube(set, "Mar", Mat("Foto_Mar", new Color(0.15f, 0.42f, 0.62f)), new Vector3(0f, -0.05f, -22f), new Vector3(80f, 0.1f, 30f));
            Cube(set, "Espuma", Mat("Foto_Espuma", new Color(0.92f, 0.96f, 1f)), new Vector3(0f, -0.03f, -7.2f), new Vector3(40f, 0.1f, 0.4f));

            var sofia = BuildGirl(set, GirlLook.Verano());
            sofia.root.localRotation = Quaternion.Euler(0f, 0f, 0f);
            sofia.rightArm.localRotation = Quaternion.Euler(-35f, 0f, -40f); // se agarra el otro brazo

            var friendA = BuildGirl(set, GirlLook.Amiga(new Color(0.8f, 0.3f, 0.3f), new Color(0.55f, 0.35f, 0.15f), true));
            friendA.root.localPosition = new Vector3(-0.75f, 0f, 0.1f);
            friendA.root.localRotation = Quaternion.Euler(0f, 12f, 0f);
            friendA.rightArm.localRotation = Quaternion.Euler(0f, 0f, 70f); // abrazando

            var friendB = BuildGirl(set, GirlLook.Amiga(new Color(0.3f, 0.65f, 0.4f), new Color(0.1f, 0.08f, 0.07f), false));
            friendB.root.localPosition = new Vector3(0.75f, 0f, 0.1f);
            friendB.root.localRotation = Quaternion.Euler(0f, -12f, 0f);
            friendB.leftArm.localRotation = Quaternion.Euler(0f, 0f, -70f);

            cam.transform.position = new Vector3(0f, 1.35f, 3.6f);
            cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));
            cam.fieldOfView = 45f;
        });

        static Texture2D RenderPhoto(string file, int width, int height, Color background, System.Action<Transform, Camera> setup)
        {
            string folder = DataFolder + "/Fotos";
            string path = folder + "/" + file + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            EnsureFolder(folder);

            Texture2D tex = null;
            Scene stage = default;
            RenderTexture rt = null;
            try
            {
                // Una escena aparte, para no ensuciar la escena abierta.
                stage = EditorSceneManager.NewPreviewScene();
                var set = new GameObject("Set_" + file);
                SceneManager.MoveGameObjectToScene(set, stage);

                var cam = new GameObject("Camara").AddComponent<Camera>();
                cam.transform.SetParent(set.transform, false);
                cam.enabled = false;
                cam.scene = stage;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = background;
                cam.nearClipPlane = 0.05f;

                // Luz principal tipo flash y una de relleno (la escena aparte no tiene luz ambiente).
                var key = new GameObject("Luz").AddComponent<Light>();
                key.transform.SetParent(set.transform, false);
                key.type = LightType.Directional;
                key.intensity = 1.1f;
                key.transform.rotation = Quaternion.Euler(25f, 160f, 0f);
                var fill = new GameObject("Relleno").AddComponent<Light>();
                fill.transform.SetParent(set.transform, false);
                fill.type = LightType.Directional;
                fill.intensity = 0.5f;
                fill.color = new Color(0.8f, 0.85f, 1f);
                fill.transform.rotation = Quaternion.Euler(10f, -150f, 0f);

                setup(set.transform, cam);

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 4;
                cam.targetTexture = rt;
                cam.Render();

                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                cam.targetTexture = null;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("2 Girls: no se pudo sacar la foto " + file + " con el modelo (" + e.Message + "). Uso el dibujo provisorio.");
                tex = null;
            }
            finally
            {
                if (rt != null) Object.DestroyImmediate(rt);
                if (stage.IsValid()) EditorSceneManager.ClosePreviewScene(stage);
            }

            if (tex == null || LooksBlank(tex, background))
            {
                if (tex != null) Object.DestroyImmediate(tex);
                return file == "Foto_Selfie" ? PlaceholderPhotos.Selfie(DataFolder) : PlaceholderPhotos.Beach(DataFolder);
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>¿Salió negra o solo con el color de fondo? Entonces el render no anduvo.</summary>
        static bool LooksBlank(Texture2D tex, Color background)
        {
            var pixels = tex.GetPixels32();
            int different = 0;
            var bg = (Color32)background;
            for (int i = 0; i < pixels.Length; i += 7)
            {
                var p = pixels[i];
                int d = Mathf.Abs(p.r - bg.r) + Mathf.Abs(p.g - bg.g) + Mathf.Abs(p.b - bg.b);
                if (d > 30 && (p.r + p.g + p.b) > 15) different++;
            }
            return different < pixels.Length / 7 / 50; // menos del 2% de la foto tiene algo
        }
    }
}
