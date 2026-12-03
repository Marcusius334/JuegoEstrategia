using UnityEngine;

public class GameController : MonoBehaviour
{
    [Header("Referencias")]
    public Troop troopPrefab; 
    public Player currentPlayer; 
    public TurnsManager turnsManager; // Asegúrate de que arrastraste el TurnsManager aquí en el Inspector
    public HexGridManager gridManager;

    private Troop activeTroop; 

    void Update()
    {
        // --- BLOQUEO ESTRICTO ---
        // Si no hay turnsManager asignado, o estamos en transición, o NO es nuestro turno -> salimos del Update
        if (turnsManager == null || TurnsManager.EstaEnTransicion || !turnsManager.EsTurnoJugador || turnsManager.PartidaTerminada)
        {
            return; // Esto "corta" el código y evita que lea los clics del ratón
        }

        // Detectar clic izquierdo (Solo llega hasta aquí si es el turno del jugador)
        if (Input.GetMouseButtonDown(0))
        {
            if (troopPrefab == null) return;
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hitCollider = Physics2D.OverlapPoint(mousePos);

            if (hitCollider != null)
            {
                HexCell clickedCell = hitCollider.GetComponent<HexCell>();
                
                if (clickedCell != null)
                {
                    if (activeTroop == null)
                    {
                        activeTroop = Instantiate(troopPrefab);
                        bool creada = activeTroop.Initialize(clickedCell, currentPlayer);

                        if (creada)
                        {
                            HumanPlayer humanPlayer = currentPlayer as HumanPlayer;

                            if (humanPlayer != null)
                            {
                                humanPlayer.ActualizarMapasInfluencia();
                            }
                        }
                        else
                        {
                            activeTroop = null;
                        }
                    }
                    else
                    {
                        activeTroop.MoveToCell(clickedCell, gridManager);
                    }
                }
            }
        }
    }
}