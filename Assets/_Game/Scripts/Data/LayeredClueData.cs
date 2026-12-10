using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Una "pista en capas" (por ejemplo, El café): varias fuentes en la casa que se contradicen,
    /// y preguntas donde la verdadera y la copia responden distinto. En cada partida se eligen
    /// algunas de estas pistas, y en las que tienen una fuente engañosa con variante se sortea
    /// hacia qué lado apunta.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Pista en capas", fileName = "Layer_Nueva")]
    public class LayeredClueData : ScriptableObject
    {
        public string id;
        public string title;

        [Tooltip("Las fuentes que aparecen en la casa cuando esta pista está en juego.")]
        public List<ClueData> sources = new List<ClueData>();

        [Tooltip("Fuente engañosa con dos versiones. En cada partida aparece una sola (sorteo).")]
        public ClueData misleadingSource;

        [Tooltip("La otra versión de la fuente engañosa (opcional). Si está, se sortea cuál aparece.")]
        public ClueData misleadingSourceAlt;

        [Header("Fuente tocada por la copia")]
        [Tooltip("Una de las fuentes buenas que la copia pudo haber cambiado antes de que llegaras (estuvo en la casa).")]
        public ClueData forgeableSource;

        [Tooltip("La versión cambiada de esa fuente. En algunas partidas aparece esta en lugar de la buena.")]
        public ClueData forgedSource;

        [TextArea(2, 5)]
        [Tooltip("Por qué esta pista no alcanza sola. Se muestra en la revelación final.")]
        public string whyNotEnough;

        public IEnumerable<ClueData> AllClues()
        {
            foreach (var c in sources) if (c != null) yield return c;
            if (misleadingSource != null) yield return misleadingSource;
            if (misleadingSourceAlt != null) yield return misleadingSourceAlt;
            if (forgedSource != null) yield return forgedSource;
        }
    }
}
