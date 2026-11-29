using UnityEngine;

public class BasePrincipal : MonoBehaviour
{
    [Header("Vida de la base")]
    [SerializeField] private int vidaMaxima = 1000;
    [SerializeField] private int vidaActual;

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
        Debug.Log("Base principal inicializada en " + casillaActual.Coordinates);
    }

    
    public void RecibirDaño(int cantidad)
    {
        if (cantidad <= 0 || vidaActual <= 0)
            return;

        vidaActual -= cantidad;
        vidaActual = Mathf.Max(0, vidaActual);

        Debug.Log("Base principal de " + propietario.name +
                " recibe " + cantidad + " de daño. Vida: " +
                vidaActual + "/" + vidaMaxima);

        // Comprobar si la base ha sido destruida.
        if (vidaActual <= 0)
        {
            DestruirBase();
        }
    }

    private void DestruirBase()
    {
        Debug.Log("¡La base principal de " + propietario.name + " ha sido destruida!");

        if (turnsManager != null)
            turnsManager.FinalizarPartida(propietario);

        Destroy(gameObject);
    }

}