# 2 Girls

Terror psicológico corto (unos 20 minutos) en primera persona. Una noche de tormenta tu pareja vuelve del pueblo, y diez minutos después golpean la puerta: es ella otra vez.

Documento de diseño: https://claude.ai/artifact/Mj5sPQKuCDTE2HSwEhKg4F

## Estado actual: prototipo jugable de punta a punta

Todo con visuales provisorios (cubos, cápsulas y UI simple). La parte visual y la atmósfera se hacen después.

- **Movimiento** en primera persona, **casa de cubos** e **interacción** con E (hojas, post-its, computadora, puertas, luces).
- **La noche completa en 7 escenas** (`NightDirector`): la llegada, el segundo golpe, recordar, primera ronda, el apagón, segunda ronda y el amanecer. Con reloj y cartel de cada escena.
- **Pistas en capas** (como en el documento de diseño): cada tema (el café, la cicatriz, Mar del Plata, el apodo) tiene varias fuentes en la casa, y alguna puede estar mal (el post-it del novio, la selfie espejada). En cada partida se sortea qué temas entran y hacia dónde apunta la fuente engañosa.
- **Secreto de la verdadera**: se sortea uno (farmacia, anillo) y la hace mentir en alguna pregunta. La evidencia solo aparece en la casa si ese secreto salió.
- **Preguntas**: aparecen a medida que encontrás datos. Le hablás a una Sofía por vez, y cada pregunta nueva gasta una acción (6 en la primera ronda, 5 en la segunda). Investigar durante una ronda también gasta.
- **Libreta (Tab)**: lo que encontraste (clic para marcarlo como dudoso) y las respuestas de cada Sofía lado a lado.
- **Decisión al amanecer, 4 finales** y la libreta revelada: qué Sofía era la copia, qué fuentes estaban mal y cuál era el secreto.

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
| E | Usar / cerrar hoja / seguir diálogo |
| Espacio | Seguir diálogo |
| Tab | Libreta |
| F | Linterna |
| Esc | Cerrar hoja, ventana, computadora o charla |
| F2 | (Para probar) saltar a la escena siguiente |

En el editor, Esc suelta el mouse. Hacé clic en la ventana de juego para volver a capturarlo.

## Cómo se juega la noche (versión de prueba)

1. **La llegada**: Sofía (buzo gris) está en la cocina. Hablale.
2. **El segundo golpe**: a los pocos segundos golpean. Abrí la puerta de entrada y hablale a la Sofía de la manta.
3. **Recordar**: quedan encerradas en el dormitorio y en el cuarto de huéspedes. Revisá la casa: computadora (escritorio), calendario y post-its (cocina), ticket (mesada), celular (mesa de luz del dormitorio).
4. **Primera ronda**: entrá a un cuarto y hablale a una. Ahí empiezan las preguntas y las acciones.
5. **El apagón**: se corta la luz. Andá al galpón (puerta trasera, al este) y subí la térmica. Revisá la guantera del auto.
6. **Segunda ronda**: más preguntas. Compará en la libreta.
7. **El amanecer**: elegís a quién dejar afuera y ves el final.

Para probar rápido, F2 salta a la escena siguiente. En `Data/Ejemplos/Noche/NightConfig` podés fijar quién es la copia (`Random Copy` apagado) o una semilla para repetir siempre el mismo sorteo. En la consola se ve qué salió en cada partida.

## Estructura del código

```
Assets/_Game/
  Scripts/
    Core/         GameInput (teclas), PlayerControlLock (frena al jugador cuando hay UI), ClueLog (datos encontrados),
                  Notebook (respuestas y datos dudosos)
    Player/       FirstPersonController
    Interaction/  Interactable (base), PlayerInteractor (rayo + E) y los objetos: Documento, Computadora, Mensaje, Puerta, Interruptor
    Data/         ScriptableObjects: ClueData (dato de la casa), DocumentData, ComputerData, QuestionData,
                  LayeredClueData (pista en capas), SecretData, NightScript (guion), NightConfig (reglas)
    Night/        NightDirector (las 7 escenas), NightRun (sorteo y respuestas), SofiaCharacter, ClueAvailability
    UI/           DocumentViewer, ComputerScreen, DialogueScreen, NotebookUI, DecisionScreen, EndingScreen,
                  NightHUD, ScreenFader, InteractionPromptUI, ScreenMessage, UIPanelAnimator, UIFactory
  Editor/
    PrototypeSceneBuilder.cs  arma la escena de prueba (menú 2 Girls)
    PrototypeSampleData.cs    todo el contenido de ejemplo (textos, pistas, preguntas, guion)
```

### Cómo sumar cosas nuevas

**Una hoja, nota o post-it nuevo:**
1. Clic derecho en Project: **Create > 2 Girls > Documento**. Escribí título y texto, y elegí Hoja o PostIt.
2. A cualquier objeto con collider agregale el componente **DocumentInteractable** y arrastrá el documento.

**Una pregunta:** **Create > 2 Girls > Pregunta**. Escribí la respuesta de la verdadera y la de la copia, y en "Unlocked By" poné qué datos la hacen aparecer. Después agregala a la lista `Questions` de `NightConfig`.

**Una pista en capas nueva:** **Create > 2 Girls > Pista en capas**. Poné sus fuentes, la fuente engañosa (y su versión alternativa si querés que se sortee), y agregala a `Layer Pool` de `NightConfig`. Las preguntas de esa pista llevan la pista en el campo `Layer`. Los objetos de la casa que muestran un dato que no siempre está llevan el componente **ClueAvailability**.

**Un secreto nuevo:** **Create > 2 Girls > Secreto de la verdadera**, con sus mentiras (pregunta + respuesta) y su evidencia. Agregalo a `Secret Pool`.

**El guion** (lo que dicen en la llegada, el golpe, el amanecer y los finales) está en `Data/Ejemplos/Noche/Guion_Noche`.

**Un dato (pista) de la casa:** **Create > 2 Girls > Pista (dato de la casa)**. Marcá `Reliable` si la fuente dice la verdad. Se puede poner en un documento, en una entrada de la computadora o en el campo "Clue On Use" de cualquier interactuable. Cuando el jugador la encuentra queda en `ClueLog`.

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

## Próximos pasos

- Más contenido: llegar a unas 12 pistas en capas y 4 secretos, como pide el diseño.
- Mirar de cerca (clic derecho) para ver manos, cara y ropa.
- Computadora: búsqueda por palabra y carpetas con contraseña.
- Visuales, luz, tormenta y sonido. Modelos de Sofía y cinemáticas de los finales.
- Pasar la UI a TextMeshPro y prefabs.
