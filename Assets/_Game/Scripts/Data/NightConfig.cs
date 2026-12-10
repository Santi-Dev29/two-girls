using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Reglas de una partida: preguntas, pistas en capas, secretos, acciones por ronda y el guion.
    /// Para probar algo puntual se puede fijar la copia y la semilla del sorteo.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Configuración de la noche", fileName = "NightConfig")]
    public class NightConfig : ScriptableObject
    {
        public NightScript script;

        [Header("Contenido")]
        public List<QuestionData> questions = new List<QuestionData>();
        public List<LayeredClueData> layerPool = new List<LayeredClueData>();
        [Tooltip("Cuántas pistas en capas entran por partida (el diseño dice 5 de unas 12).")]
        public int layersPerNight = 5;
        public List<SecretData> secretPool = new List<SecretData>();

        [Tooltip("Pruebas físicas y pedidos de las Sofías.")]
        public List<TestData> tests = new List<TestData>();

        [Tooltip("Marcas que traen las Sofías (vendas, raspones). Cada una recibe una distinta.")]
        public List<MarkData> markPool = new List<MarkData>();

        [Header("Que nada sea seguro")]
        [Tooltip("Chance de que la copia use lo que aprendió en un tema que ya tocaste.")]
        [Range(0f, 1f)] public float copyLearnChance = 0.8f;
        [Tooltip("Chance base de que la verdadera responda nerviosa. Sube con el enojo.")]
        [Range(0f, 1f)] public float realNervousChance = 0.15f;
        [Tooltip("Cuánto sube esa chance por cada punto de enojo.")]
        [Range(0f, 1f)] public float nervousPerAnger = 0.2f;
        [Tooltip("Con este enojo ya no se deja probar.")]
        public int angerToRefuse = 3;
        [Tooltip("Chance de que la copia haya cambiado una fuente buena de alguna pista.")]
        [Range(0f, 1f)] public float forgeChance = 0.6f;

        [Header("Acciones por ronda")]
        public int round1Actions = 6;
        public int round2Actions = 5;
        public int lastHourActions = 3;

        [Header("Las Sofías solas")]
        [Tooltip("Cada cuántos segundos (mínimo y máximo) una Sofía hace algo por su cuenta durante las rondas.")]
        public Vector2 ambientEverySeconds = new Vector2(25f, 45f);

        [Header("Para probar")]
        [Tooltip("Si está apagado, la copia siempre es la de 'forcedCopy'.")]
        public bool randomCopy = true;
        public SofiaId forcedCopy = SofiaId.Manta;

        [Tooltip("0 = al azar. Otro número = siempre el mismo sorteo.")]
        public int seed = 0;

        [Header("Escena 3: Recordar")]
        [Tooltip("La escena termina sola después de estos segundos...")]
        public float recallMaxSeconds = 180f;
        [Tooltip("...o al encontrar esta cantidad de datos (0 = no cuenta). También termina si le hablás a una.")]
        public int cluesToEndRecall = 5;

        [Tooltip("Segundos entre la charla de la llegada y el golpe en la puerta.")]
        public float secondsUntilKnock = 15f;
    }
}
