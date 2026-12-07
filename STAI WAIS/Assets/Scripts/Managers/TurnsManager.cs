using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class TurnsManager : MonoBehaviour
{
    [Header("Botón cambio de turno")]
    [SerializeField] private Button botonCambioTurno;
    [SerializeField] private TextMeshProUGUI textoDelBoton;

    [Header("Interfaz")]
    [SerializeField] private TextMeshProUGUI textoDeFase;
    [SerializeField] private TextMeshProUGUI textoDeTurno;
    [SerializeField] private Image turnoContainer;

    [Header("UI de Transición de Fase")]
    [SerializeField] private CanvasGroup panelTransicion;
    [SerializeField] private TextMeshProUGUI textoTransicion;
    [SerializeField] private float duracionAnimacion = 0.8f;

    [Header("Botón de la tienda")]
    [SerializeField] private GameObject boton;

    [Header("Referencia jugadores")]
    [SerializeField] private HumanPlayer jugadorHumano;
    [SerializeField] private AIPlayer jugadorEnemigo;

    [Header("Final de partida")]
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private TextMeshProUGUI textoVictoria;

    public enum Fase { Construccion, Movimiento, Ataque }
    private bool enTurno;
    public Fase faseActual;
    private bool estaEnTransicion = false;
    private bool partidaTerminada = false;
    public bool PartidaTerminada => partidaTerminada;

    //Variable general para deshabilitar las casillas:
    public static bool EstaEnTransicion { get; private set; }

    public bool EsTurnoJugador => enTurno;

    private void BuscarAIPlayer()
    {
        // Si ya tenemos una referencia, no hacemos nada
        if (jugadorEnemigo != null)
            return;

        // Buscar los AIPlayer existentes en la escena
        AIPlayer[] jugadoresIA = FindObjectsByType<AIPlayer>(
            FindObjectsSortMode.None
        );

        if (jugadoresIA.Length > 0)
        {
            jugadorEnemigo = jugadoresIA[0];

            Debug.Log(
                "TurnManager: AIPlayer encontrado automáticamente: "
                + jugadorEnemigo.gameObject.name
            );
        }
        else
        {
            Debug.LogError(
                "TurnManager: NO EXISTE ningún AIPlayer activo en la escena."
            );
        }
    }

    void Start()
    {
        BuscarAIPlayer();

        enTurno = true;
        faseActual = Fase.Construccion;
        boton.SetActive(true);

        // El resto de vuestro código continúa igual...
            
        enTurno = true;
        faseActual = Fase.Construccion;

        if (panelTransicion != null)
        {
            panelTransicion.alpha = 0f;
            panelTransicion.blocksRaycasts = false;
        }

        ActButton();
        ActFaseTexto();
        ActTurnoTexto();
        if (jugadorHumano != null)
        {
            jugadorHumano.PlayerTurnStart();
            jugadorHumano.ActualizarMapasInfluencia();
        }
        else 
        {
            Debug.LogError("TurnsManager: No hay HumanPlayer asignado.");
        }
    }

    private void ActButton()
    {
        switch (faseActual)
        {
            case Fase.Construccion: ActualizarBoton("Mover y atacar", Color.blue); break;
            case Fase.Movimiento: ActualizarBoton("Pasar turno", Color.red); break;
            //case Fase.Ataque: ActualizarBoton("Pasar turno", Color.green); break;
            default: ActualizarBoton("ERROR", Color.gray); break;
        }
    }

    private void ActualizarBoton(string texto, Color colorBase)
    {
        textoDelBoton.text = texto;
        ColorBlock cb = botonCambioTurno.colors;
        cb.normalColor = colorBase;
        cb.highlightedColor = Color.Lerp(colorBase, Color.white, 0.3f);
        cb.pressedColor = Color.Lerp(colorBase, Color.black, 0.3f);
        cb.colorMultiplier = 1f;
        cb.selectedColor = colorBase;
        botonCambioTurno.colors = cb;

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void PressButton()
    {
        if (estaEnTransicion || !enTurno || partidaTerminada) return;

        if (jugadorHumano == null)
        {
            Debug.LogError($"TurnsManager ({gameObject.scene.name}, ID {GetInstanceID()}): falta HumanPlayer.", this);
            return;
        }

        switch (faseActual)
        {
            case Fase.Construccion:
                boton.SetActive(false); //Desactivamoms la tienda
                faseActual = Fase.Movimiento;
                StartCoroutine(AnimarTransicionFase());
                break;
            case Fase.Movimiento:
                //faseActual = Fase.Ataque;
                enTurno = false;
                StartCoroutine(SecuenciaTurnoEnemigo()); // Lanzamos la secuencia de la IA
                //StartCoroutine(AnimarTransicionFase());
                break;
            /* case Fase.Ataque:
                enTurno = false; // Bloqueamos tus clics
                StartCoroutine(SecuenciaTurnoEnemigo()); // Lanzamos la secuencia de la IA
                break; */
        }
    }

    
    private IEnumerator SecuenciaTurnoEnemigo()
    {
        // Buscar la IA por si no estaba asignada inicialmente
        BuscarAIPlayer();
        if(jugadorEnemigo != null) jugadorEnemigo.PlayerTurnStart();

        // =========================================
        // FASE 1: CONSTRUCCION
        // =========================================

        faseActual = Fase.Construccion;

        yield return StartCoroutine(AnimarTransicionFase());

        if (jugadorEnemigo != null)
        {
            jugadorEnemigo.PerformConstructionPhase();
        }

        yield return new WaitForSeconds(1f);

        // =========================================
        // FASE 2: MOVIMIENTO
        // =========================================

        faseActual = Fase.Movimiento;

        yield return StartCoroutine(AnimarTransicionFase());

        if (jugadorEnemigo != null)
        {
            jugadorEnemigo.PerformMovementPhase();
        }

        if (jugadorEnemigo != null)
        {
            jugadorEnemigo.PerformAttackPhase();
        }

        yield return new WaitForSeconds(1f);

        // =========================================
        // FASE 3: ATAQUE
        // =========================================

        /* faseActual = Fase.Ataque;

        yield return StartCoroutine(AnimarTransicionFase()); 

        if (jugadorEnemigo != null)
        {
            jugadorEnemigo.PerformAttackPhase();
        }

        yield return new WaitForSeconds(1f);*/

        // =========================================
        // DEVOLVER EL TURNO AL JUGADOR
        // =========================================
        if (partidaTerminada) yield break;
        if (jugadorHumano == null)
        {
            Debug.LogError($"TurnsManager ({gameObject.scene.name}, ID {GetInstanceID()}): HumanPlayer no disponible al devolver el turno.", this);
            yield break;
        }
        jugadorHumano.PlayerTurnStart();
        jugadorHumano.ActualizarMapasInfluencia();
        jugadorHumano.ReiniciarTropas();

        enTurno = true;
        boton.SetActive(true); //Activamos la tienda
        faseActual = Fase.Construccion;

        yield return StartCoroutine(AnimarTransicionFase());

        Debug.Log("TurnManager: Vuelve el turno del jugador.");
    }


    private IEnumerator AnimarTransicionFase()
    {
        estaEnTransicion = true;
        EstaEnTransicion = true;
        panelTransicion.blocksRaycasts = true;

        if (faseActual == Fase.Construccion)
            textoTransicion.text = (enTurno ? "TU TURNO\n" : "TURNO DEL ENEMIGO\n") + "FASE DE " + faseActual.ToString().ToUpper();
        else
            textoTransicion.text = "FASE DE " + faseActual.ToString().ToUpper();
        
        float tiempo = 0f;
        float mitadDuracion = duracionAnimacion / 2f;

        while (tiempo < mitadDuracion)
        {
            tiempo += Time.deltaTime;
            panelTransicion.alpha = Mathf.Lerp(0f, 1f, tiempo / mitadDuracion);
            yield return null;
        }
        panelTransicion.alpha = 1f;

        ActButton();
        ActFaseTexto();
        ActTurnoTexto();

        tiempo = 0f;
        while (tiempo < mitadDuracion)
        {
            tiempo += Time.deltaTime;
            panelTransicion.alpha = Mathf.Lerp(1f, 0f, tiempo / mitadDuracion);
            yield return null;
        }
        panelTransicion.alpha = 0f;

        panelTransicion.blocksRaycasts = false;
        estaEnTransicion = false;
        EstaEnTransicion = false;
    }

    private void ActFaseTexto() { textoDeFase.text = "Fase de " + faseActual.ToString(); }
    private void ActTurnoTexto() 
    {
        textoDeTurno.text = enTurno ? "Turno Rebeldes" : "Turno imperio";
        ActualizarColorTurno();
    }

    public void FinalizarPartida(Player propietarioBaseDestruida)
    {
        if (partidaTerminada) return;

        partidaTerminada = true;
        enTurno = false;
        EstaEnTransicion = false;
        estaEnTransicion = false;

        /*string ganador;

        if (propietarioBaseDestruida == jugadorHumano)
            ganador = "¡GANA LA IA!";
        else
            ganador = "¡VICTORIA DEL JUGADOR!";

        Debug.Log(ganador);

        if (panelVictoria != null)
            panelVictoria.SetActive(true);

        if (textoVictoria != null)
            textoVictoria.text = ganador;

        enTurno = false;
        EstaEnTransicion = false;
        estaEnTransicion = false;*/

        StopAllCoroutines();

        if (propietarioBaseDestruida == jugadorHumano)
            SceneManager.LoadScene("Lose");
        else
            SceneManager.LoadScene("Win");
    }
    private void ActualizarColorTurno()
    {
        if (turnoContainer == null) return;

        turnoContainer.color = enTurno ? Color.blue : Color.red;
    }
}
