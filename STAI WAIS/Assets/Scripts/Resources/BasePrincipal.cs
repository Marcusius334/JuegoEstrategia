using UnityEngine;
using UnityEngine.UI;

public class BasePrincipal : MonoBehaviour
{
    [Header("Vida de la base")]
    [SerializeField] private int vidaMaxima = 1000;
    [SerializeField] private int vidaActual;
    [SerializeField] private Image barraVida;

    [Header("Visuales de las bases")]
    [SerializeField] private GameObject visualRebeldes;
    [SerializeField] private GameObject visualImperio;


    private Player propietario;
    private HexCell casillaActual;
    private TurnsManager turnsManager;

    public int VidaActual => vidaActual;
    public int VidaMaxima => vidaMaxima;
    public Player Propietario => propietario;
    public HexCell CasillaActual => casillaActual;


    private void Awake()
    {
        vidaActual = vidaMaxima;
        turnsManager = FindAnyObjectByType<TurnsManager>();
    }

    public void Inicializar(HexCell casilla, Player jugador)
    {
        if (casilla == null || jugador == null)
        {
            Debug.LogError("No se pudo inicializar la base principal.");
            return;
        }

        casillaActual = casilla;
        propietario = jugador;

        transform.position = casilla.transform.position;

        ActualizarSprite();
        Debug.Log("Base principal inicializada en " + casillaActual.Coordinates);
    }

    
    public void RecibirDaño(int cantidad)
    {
        if (cantidad <= 0 || vidaActual <= 0)
            return;

        vidaActual -= cantidad;
        vidaActual = Mathf.Max(0, vidaActual);

        ActualizarBarra();

        Debug.Log("Base principal de " + propietario.name +
                " recibe " + cantidad + " de daño. Vida: " +
                vidaActual + "/" + vidaMaxima);

        // Comprobar si la base ha sido destruida.
        if (vidaActual <= 0)
        {
            DestruirBase();
        }
    }

    private void ActualizarBarra()
    {
        if (barraVida != null)
        {
            // fillAmount va de 0.0 a 1.0, por eso dividimos
            barraVida.fillAmount = (float)vidaActual / vidaMaxima;
        }
    }

    private void DestruirBase()
    {
        Debug.Log("¡La base principal de " + propietario.name + " ha sido destruida!");

        if (turnsManager != null)
            turnsManager.FinalizarPartida(propietario);

        Destroy(gameObject);
    }
    private void ActualizarSprite()
    {
        if (visualRebeldes == null || visualImperio == null)
        {
            Debug.LogError("Faltan los objetos visuales de las bases.");
            return;
        }

        if (propietario is HumanPlayer)
        {
            visualRebeldes.SetActive(true);
            visualImperio.SetActive(false);
        }
        else if (propietario is AIPlayer)
        {
            visualRebeldes.SetActive(false);
            visualImperio.SetActive(true);
        }
    }
}