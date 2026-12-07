using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;
using System.Linq;

public class HumanPlayer : Player
{
    //Funcion 1 (probablemente sea un OnMouseDown o similar)
        //Tiene que poder tocar a las tropas
        //Comprobar si es suyaa
        //Y entonces se marca como seleccionada la tropa
        //Se pulsa que otra casilla a la que quiere mover la tropa
        //Se activa la funcion de la tropa de moverse a esa casilla
    //=====================================

    //Funcion 2 (probablemente sea un OnMouseDown o similar)
        //Tiene que poder tocar las estaciones
        //Comprobar si es suya
        //Y entonces se entra al menu de comprar tropas
        //Se pulsa las tropas a comprar
        //Cada vez que se compre una tropa se activa la funcion comprar tropas de la estacion
    //=====================================
    public Troop selectedTroop;
    private Troop selectedAttackTroop;
    private List<HexCoordinates> validPositions;//Cosa para bordear y desbordear las casillas a las que se mueve
    private List<HexNode> validNodes; //Cosa para mover la tropa
    private List<HexCell> inAttackRange; //Cosa para marcar rango de ataque 
    [SerializeField] private HexGridManager gridManager;
    [SerializeField] private TacticalInfluenceManager influenceMap;

    [Header("Interfaz de usuario")]
    [SerializeField] private TextMeshProUGUI textoCreditos;
    [SerializeField] private TextMeshProUGUI textoChatarra;
    [SerializeField] private TextMeshProUGUI textoTritio;
    [SerializeField] private TextMeshProUGUI textoCristales;

    private List<Troop> tropasActivas = new List<Troop>();

    void Start(){
        validPositions = new List<HexCoordinates>{};
        validNodes = new List<HexNode> {};
        inAttackRange = new List<HexCell> {};
    }
    public void ActualizarMapasInfluencia()
    {
        // Buscar el manager si no está asignado en el Inspector.
        if (influenceMap == null)
        {
            influenceMap = FindFirstObjectByType<TacticalInfluenceManager>();
        }

        if (influenceMap == null)
        {
            Debug.LogError(
                "HumanPlayer: No se ha encontrado TacticalInfluenceManager."
            );
            return;
        }

        Debug.Log("HUMAN PLAYER: Actualizando mapas de influencia.");

        influenceMap.RefreshMaps(this);

        Debug.Log("HUMAN PLAYER: Actualización de mapas solicitada.");
    }
    // --- NUEVO: Necesitamos leer el turno ---
    public TurnsManager turnsManager;

    void Update()
    {
        // --- BLOQUEO ESTRICTO DE TURNO ---
        if (turnsManager == null || TurnsManager.EstaEnTransicion || !turnsManager.EsTurnoJugador) return;

        ActText();

        if (!Input.GetMouseButtonDown(0)) return;

        // --- BLOQUEO SI EL RATÓN ESTÁ SOBRE UN BOTÓN O VENTANA DE LA UI ---
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    
        //en caso de que hayan varios coliders, obtiene todos y escoge el de la nave
        RaycastHit2D[] hits = Physics2D.RaycastAll(mousePos, Vector2.zero);
        RaycastHit2D hit = new RaycastHit2D();

        foreach (RaycastHit2D currentHit in hits)
        {
            if (currentHit.collider.GetComponentInParent<Troop>() != null)
            {
                hit = currentHit;
                break;
            }
            if (hit.collider == null)
            {
                hit = currentHit;
            }
        }

        if (turnsManager.faseActual == TurnsManager.Fase.Construccion)
        {
            Construir(hit);
        }
        else if (turnsManager.faseActual == TurnsManager.Fase.Movimiento)
        {
            Movimiento(hit);
            Ataque(hit);
        }
        /* else if (turnsManager.faseActual == TurnsManager.Fase.Ataque)
        {
            Ataque(hit);
        } */
    }

    private void ActText()
    {
        textoCreditos.text = /*"Creditos: " +*/ creditos.ToString();
        textoChatarra.text = /*"Chatarra: " + */ chatarra.ToString();
        textoTritio.text = /*"Tritio: " +*/ tritio.ToString();
        textoCristales.text = /*"Cristales Kayber: " +*/ cristal.ToString();
    }

    // =========================================
    //
    // FASE 1: CONSTRUCCION
    //
    // =========================================
    private void Construir(RaycastHit2D hit)
    {
        if (selectedTroop == null) return;
            Debug.Log("Hay tropa seleccionada: " + selectedTroop.name);
            if (hit.collider != null)
            {
                HexCell clickedCell = hit.collider.GetComponent<HexCell>();
                
                if (clickedCell != null)
                {
                    Debug.Log("Hay casilla sleccionada");

                    //Comprobamos si se intenta construir sobre una estructura:
                    if (clickedCell.HasStructure) return;
                    
                    //Comprobamos si hay estructura válida:
                    bool sePuedeConstruir = true;
                    if (!clickedCell.tieneBaseCerca) 
                    {
                        sePuedeConstruir = false;
                        foreach (StructureTpe estructura in selectedTroop.estructurasConstruibles) {
                            if (clickedCell.ComprobarEstructuraCercana(estructura)) sePuedeConstruir = true;
                        }
                    }

                    if (!sePuedeConstruir) return;

                    //Creamos la nave:
                    Troop nuevaTropa = Instantiate(selectedTroop);
                    if (nuevaTropa.Initialize(clickedCell, this))
                    {
                        //Reseteamos valores:
                        selectedTroop = null;
                        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

                        ActualizarMapasInfluencia();
                    }

                    //Añadimos la nueva tropa a la lista de tropas:
                    tropasActivas.Add(nuevaTropa);

                    //Desmarcamos las casillas marcadas
                    foreach (Structure estructura in gridManager.estructuras) {
                        Debug.Log("1");
                        if (nuevaTropa.estructurasConstruibles.Contains(estructura.StructureType))
                        {
                            Debug.Log("2");
                            HexCell estrcuturaCell = estructura.GetComponentInParent<HexCell>();

                            for (int i = 0; i < 6; i++) 
                            {
                                Debug.Log("3");
                                HexCoordinates coordinates = estrcuturaCell.Coordinates.GetNeighbor(i);
                                if (gridManager.CoordinateInWorld(coordinates))
                                {
                                    Debug.Log("4");
                                    HexCell neighbourCell = gridManager.GetCell(coordinates);

                                    if (!nuevaTropa.impassableTerrains.Contains(neighbourCell.TerrainType))
                                    {
                                        Debug.Log("5");
                                        neighbourCell.EnableBorder(false);
                                    }
                                }
                            }
                        }
                    }

                    gridManager.DesmarcarVecinasBase();
                }
            }
    }

    // =========================================
    //
    // FASE 2: MOVIMIENTO
    //
    // =========================================
    private void Movimiento(RaycastHit2D hit)
    {
        DisableAttackRange();
        //reseteo de los bordes de las posiciones valid
        if(validPositions.Count > 0)
        {
            Debug.Log("entra");
            foreach(HexCoordinates position in validPositions)
            {
                HexCell hex = gridManager.GetCell(position);
                //Debug.Log("Hexexexe");
                hex.EnableBorder(false);
            }
            validPositions = new List<HexCoordinates> {};
        }
        
        if (hit.collider != null)
        {
            Debug.Log("Testing mover tropas: se ha clickado algo");

            Troop clickedTroop = hit.collider.GetComponent<Troop>();

            Debug.Log("Cosa clicada -> "+hit);

            if (clickedTroop == null) Debug.Log("Testing mover tropas: No se ha encontrado tropa");
            else Debug.Log("Testing mover tropas: Se ha encontrado tropa: ");

            HexCell clickedCell = hit.collider.GetComponent<HexCell>();

            if (clickedTroop != null && clickedTroop.owner == this)
            {
                //Comprobamos si ya se ha movido:
                if (clickedTroop.EstadoMovimiento()) {
                    Debug.Log("Testing mover tropas: La tropa " + clickedTroop.name + " ya se ha movido, no se puede volver a mover");
                    return;
                }
                
                selectedTroop = clickedTroop;
                //Debug.Log("Testing mover tropas: Tropa seleccionada: " + selectedTroop.name);

                // Actualizar los mapas antes de calcular las posiciones válidas.
                ActualizarMapasInfluencia();

                if (influenceMap == null) return;

                //Mostramos las posiciones válidas:
                validNodes = PathfindingDijkstra.GetValidNodes(gridManager, clickedTroop, influenceMap);
                foreach(HexNode node in validNodes)
                {
                    validPositions.Add(node.coordinates);
                }
                
                foreach(HexCoordinates position in validPositions)
                {
                    HexCell hex = gridManager.GetCell(position);
                    hex.EnableBorder(true);
                }
            }
            else if (selectedTroop != null && clickedCell != null)
            {
                Debug.Log("Testing mover tropas: Casilla seleccionada");

                //Comprobamos si se intenta construir sobre una estructura:
                if (clickedCell.HasStructure) return;

                /*selectedTroop.MoveToCell(clickedCell, gridManager);
                selectedTroop = null; */
                // Guardamos la tropa y su posición anterior.
                Troop troopToMove = selectedTroop;
                HexCell previousCell = troopToMove.currentCell;

                // Intentamos moverla.
                List<HexCell> path = new List<HexCell> {};
                List<HexCoordinates> coordinates = new List<HexCoordinates> {};
                foreach (HexNode node in validNodes)
                {
                    if(node.coordinates.Q == clickedCell.Coordinates.Q && node.coordinates.R == clickedCell.Coordinates.R)
                    {
                        coordinates = PathfindingManager.GetPath(node);
                        break;
                    }
                }

                foreach (HexCoordinates coordinate in coordinates)
                {
                    path.Add(gridManager.GetCell(coordinate));
                }
                troopToMove.MovePath(path, gridManager);

                // Comprobamos si realmente se ha movido.
                bool seHaMovido = troopToMove.currentCell != previousCell;

                selectedTroop = null;

                // Si se ha movido, actualizamos todos los mapas.
                if (seHaMovido)
                {
                    ActualizarMapasInfluencia();
                }
            }
        }
    }

    // =========================================
    // FASE 3: ATAQUE
    // =========================================

    
    private void Ataque(RaycastHit2D hit)
    {
        if (hit.collider == null) return;

        // Comprobar si hemos pulsado una tropa o una base principal
        Troop clickedTroop = hit.collider.GetComponentInParent<Troop>();
        BasePrincipal clickedBase = hit.collider.GetComponentInParent<BasePrincipal>();

        if (clickedTroop == null && clickedBase == null) return;

        //Resetear las casillas marcadas del inAttackRange por si acaso
        DisableAttackRange();
        

        // 1. Si no tenemos ninguna tropa seleccionada,
        // seleccionamos una tropa propia.

        if (selectedAttackTroop == null)
        {
            if (clickedTroop != null && clickedTroop.owner == this)
            {
                if (clickedTroop.EstadoAtaque())
                {
                    Debug.Log("Testing atacar tropas: La tropa " + clickedTroop.name + " ya ha atacado, no puede volver a atacar");
                    return;
                }

                selectedAttackTroop = clickedTroop;
                Debug.Log("Tropa atacante seleccionada: " + selectedAttackTroop.name);

                EnableRange();

            }

            return;
        }

        // 2. Si pulsamos otra tropa propia,
        // cambiamos la selección.

        if (clickedTroop != null && clickedTroop.owner == this)
        {
            if (clickedTroop.EstadoAtaque())
            {
                Debug.Log("Testing atacar tropas: La tropa " + clickedTroop.name + " ya se ha atacado, no puede volver a atacar");
                return;
            }

            selectedAttackTroop = clickedTroop;
            Debug.Log("Nueva tropa atacante seleccionada: " + selectedAttackTroop.name);
            EnableRange();
            return;
        }

        // 3. Comprobar que tenemos una tropa atacante válida.

        if (selectedAttackTroop.currentCell == null)
        {
            Debug.LogWarning("No se puede atacar: la tropa atacante no tiene casilla.");
            DisableAttackRange();
            return;
        }

        

        // 4. Calcular distancia y comprobar rango de ataque.

        HexCell casillaObjetivo = null;

        if (clickedTroop != null)
            casillaObjetivo = clickedTroop.currentCell;
        else if (clickedBase != null)
            casillaObjetivo = clickedBase.CasillaActual;

        if (casillaObjetivo == null)
        {
            Debug.LogWarning("No se puede atacar: el objetivo no tiene casilla.");
            return;
        }

        int distancia = selectedAttackTroop.currentCell.Coordinates.DistanceTo(
            casillaObjetivo.Coordinates
        );

        if (distancia > selectedAttackTroop.range)
        {
            Debug.Log(
                "Objetivo fuera de alcance. Distancia: " +
                distancia + " | Rango: " + selectedAttackTroop.range
            );

            return;
        }

        // 5. Ejecutar ataque.

        if (clickedTroop != null)
        {
            Debug.Log(selectedAttackTroop.name + " ataca a " + clickedTroop.name);

            selectedAttackTroop.Attack(clickedTroop);
            ActualizarMapasInfluencia();
        }
        else if (clickedBase != null)
        {
            if (clickedBase.Propietario == this)
            {
                Debug.Log("No puedes atacar tu propia base principal.");
                return;
            }

            Debug.Log(selectedAttackTroop.name + " ataca a la base principal.");

            selectedAttackTroop.Attack(clickedBase);
        }
    }

    private void EnableRange()
    {
        //Esto marca el rango de ataque
        HexCoordinates startCoordinates = selectedAttackTroop.currentCell.Coordinates;
        List<HexCoordinates> visited = new List<HexCoordinates> {startCoordinates};
        List<HexCoordinates> visiting = new List<HexCoordinates> {startCoordinates};
        List<HexCoordinates> toVisit = new List<HexCoordinates> {startCoordinates};
        
        for(int distance = 0; distance <= selectedAttackTroop.range; distance++)
        {
            visiting = toVisit;
            toVisit = new List<HexCoordinates>();
            foreach(HexCoordinates coordinate in visiting)
            {
                int[] directions = {0,1,2,3,4,5};

                foreach (int direction in directions)
                {
                    HexCoordinates newCoordinates = coordinate.GetNeighbor(direction);
                    if (gridManager.CoordinateInWorld(newCoordinates))
                    {
                        visited.Add(coordinate);
                        if(!visited.Contains(newCoordinates))
                        {
                            toVisit.Add(newCoordinates);
                        }
                    }
                }
            }
        }

        visited.Remove(startCoordinates);
        foreach(HexCoordinates coordinate in visited)
        {
            HexCell cell = gridManager.GetCell(coordinate);
            inAttackRange.Add(cell);
            cell.EnableAttackBorder(true);
        }
    }

    private void DisableAttackRange()
    {
        if(inAttackRange.Count > 0)
        {
            foreach(HexCell cell in inAttackRange)
            {
                cell.EnableAttackBorder(false);
            }
            inAttackRange = new List<HexCell> {};
        }
    }


    //Resetear los valores de topas las tropas:
    public void ReiniciarTropas()
    {
        foreach(Troop tropa in tropasActivas)
        {
            tropa.ReiniciarEstado();
        }
    }

    //Eliminar la tropa de la lista al morir:
    public void EliminarTropa(Troop tropa)
    {
        tropasActivas.Remove(tropa);
    }
}

