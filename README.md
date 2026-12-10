# 2 Girls

Terror psicológico corto (unos 20 minutos) en primera persona. Una noche de tormenta tu pareja vuelve del pueblo, y diez minutos después golpean la puerta: es ella otra vez.

Documento de diseño: https://claude.ai/artifact/Mj5sPQKuCDTE2HSwEhKg4F

## Estado actual: base jugable (prototipo)

- Movimiento en primera persona: caminar, correr, agacharse, mirar con el mouse y cabeceo al caminar.
- Casa provisoria hecha con cubos: living, cocina, pasillo, dormitorio, baño, cuarto de huéspedes, escritorio, galería y galpón.
- Sistema de interacción: apuntás con el centro de la pantalla, aparece el texto ("E  Leer la hoja") y apretás **E**.
- Hojas y post-its que aparecen en pantalla con animación.
- Computadora con una pantalla provisoria: se prende con animación y tiene un escritorio con 4 apps (Chat, Mail, Fotos, Notas).
- Puertas que se abren (una con llave como ejemplo), interruptor de luz, y la térmica del galpón que apaga toda la casa.
- Registro de pistas: lo que descubrís queda anotado ("Anotado en la libreta: ...") y queda listo para la libreta.

## Cómo abrirlo

1. Cloná el repo.
2. En Unity Hub: **Add > Add project from disk** y elegí la carpeta `two-girls`. Abrilo con Unity 6 (6000.0.x).
3. La primera vez Unity importa los paquetes. Si pregunta si querés activar el nuevo Input System, decí que **sí** (se reinicia el editor). El código funciona con los dos sistemas de input igual.
4. En la barra de menú: **2 Girls > Construir escena de prototipo**. Esto arma la escena `Assets/_Game/Scenes/Prototipo_Casa.unity` y la abre.
5. Dale **Play**.

Podés volver a correr el paso 4 cuando quieras. La escena se arma de nuevo, pero los textos de ejemplo (`Assets/_Game/Data/Ejemplos`) no se pisan, así que lo que edites ahí se mantiene. Si querés volver a los textos originales, usá **2 Girls > Reconstruir todo (borra los textos de ejemplo)**.

### URP

El proyecto trae el paquete URP. Si en **Project Settings > Graphics** no hay un URP Asset asignado, todo se ve igual con el render común, así que podés probar sin configurar nada. Para pasar a URP: **Create > Rendering > URP Asset (with Universal Renderer)**, asignalo en **Project Settings > Graphics** y en **Quality**, y después volvé a correr **2 Girls > Construir escena de prototipo** para que los materiales usen el shader de URP.

## Controles

| Tecla | Acción |
|---|---|
| WASD | Caminar |
| Mouse | Mirar |
| Shift | Caminar rápido |
| Ctrl o C | Agacharse |
| E | Usar / cerrar hoja |
| Esc | Cerrar hoja, ventana o computadora |

En el editor, Esc suelta el mouse. Hacé clic en la ventana de juego para volver a capturarlo.

## Qué probar en la escena

- Arrancás en el living mirando un **cubo rojo**: con E se abre una hoja de prueba.
- Al lado de la puerta de entrada: un **post-it** y un **interruptor de luz**.
- Cocina: una **lista de compras** sobre la mesa, un **post-it** en la heladera y el **termo**.
- Escritorio (al norte, a la derecha): la **computadora**.
- Baño: el **espejo**.
- Saliendo por la puerta trasera (este) está el **galpón**, con el **auto** y el **tablero de luz** (apagón).
- Dos cápsulas son las Sofías de prueba. El cuarto de huéspedes está cerrado con llave como ejemplo.

## Estructura del código

```
Assets/_Game/
  Scripts/
    Core/         GameInput (teclas), PlayerControlLock (frena al jugador cuando hay UI), ClueLog (pistas descubiertas)
    Player/       FirstPersonController
    Interaction/  Interactable (base), PlayerInteractor (rayo + E) y los objetos: Documento, Computadora, Mensaje, Puerta, Interruptor
    Data/         ScriptableObjects: ClueData (pista), DocumentData (hoja/post-it), ComputerData (apps y entradas)
    UI/           DocumentViewer, ComputerScreen, InteractionPromptUI, ScreenMessage, UIPanelAnimator, UIFactory
  Editor/
    PrototypeSceneBuilder.cs  arma la escena de prueba (menú 2 Girls)
```

### Cómo sumar cosas nuevas

**Una hoja, nota o post-it nuevo:**
1. Clic derecho en Project: **Create > 2 Girls > Documento**. Escribí título y texto, y elegí Hoja o PostIt.
2. A cualquier objeto con collider agregale el componente **DocumentInteractable** y arrastrá el documento.

**Una pista:** **Create > 2 Girls > Pista**. Se puede poner en un documento, en una entrada de la computadora o en el campo "Clue On Use" de cualquier interactuable. Cuando el jugador la encuentra queda en `ClueLog`.

**Contenido de la computadora:** abrí `Data/Ejemplos/Computer_Novio` y agregá apps o entradas desde el Inspector.

**Un tipo de interacción nuevo** (por ejemplo, hablar con Sofía, el celular o el calendario): creá un script que herede de `Interactable` e implementá `OnInteract`. Si abre una UI, llamá a `PlayerControlLock.Lock(this)` al abrir y a `PlayerControlLock.Unlock(this)` al cerrar.

```csharp
public class CalendarInteractable : Interactable
{
    protected override void OnInteract(PlayerInteractor who)
    {
        // abrir la UI del calendario
    }
}
```

## Próximos pasos (según el diseño)

- Libreta (Tab) leyendo de `ClueLog`, con dos columnas.
- Desbloqueo de preguntas a partir de pistas y conversación de prueba con una Sofía.
- Computadora: búsqueda por palabra, carpetas con contraseña, chats con burbujas.
- Pasar los textos de UI a TextMeshPro y los paneles a prefabs.
- Sonido (pasos, lluvia en la chapa, puertas).
