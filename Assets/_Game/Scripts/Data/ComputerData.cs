using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoGirls.Data
{
    /// <summary>
    /// Contenido de la computadora del novio: apps (Chat, Mail, Fotos, Notas) y sus entradas.
    /// Por ahora cada entrada es un texto; después se pueden sumar chats con mensajes,
    /// fotos reales, búsqueda por palabra y carpetas con contraseña.
    /// </summary>
    [CreateAssetMenu(menuName = "2 Girls/Computadora", fileName = "Computer_Nueva")]
    public class ComputerData : ScriptableObject
    {
        public string desktopTitle = "Escritorio";
        public string clock = "23:47";
        public List<ComputerApp> apps = new List<ComputerApp>();
    }

    [Serializable]
    public class ComputerApp
    {
        public string name = "App";
        public Color color = new Color(0.3f, 0.5f, 0.7f);
        public List<ComputerEntry> entries = new List<ComputerEntry>();
    }

    [Serializable]
    public class ComputerEntry
    {
        public string title;

        [TextArea(4, 20)]
        public string body;

        [Tooltip("Imagen opcional (para la app Fotos). Se muestra arriba del texto.")]
        public Texture2D image;

        [Tooltip("Pista que se descubre al abrir esta entrada (opcional).")]
        public ClueData clue;
    }
}
