using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using Unity.IO.LowLevel.Unsafe;

public class PathfindingManager
{
    //Tipo de tropa
    protected static Troop troop;

    //GridManager para obtener el terreno
    protected static HexGridManager gridManager;
    protected static TacticalInfluenceManager influenceMap;

    //Saber qué casillas han sido visitadas
    protected static List<HexNode> closed = new List<HexNode>(); 

    //Saber el orden de las casillas visitando por su prioridad (número más pequeño mayor prioridad)
    //Al añadir algo luego hay que poner -> visiting.Sort((a, b) => a.priority.CompareTo(b.priority));
    protected static List<HexNode> visiting = new List<HexNode>();
    protected static int strategy;

    // ================================
    // Poner casilla en visitando
    // ================================
    protected static void AddToVisiting(HexNode hex)
    {
        if (!closed.Any(x => SameNode(x, hex)) && hex.priority < int.MaxValue)
        {
            int index = visiting.FindIndex(x => SameNode(x, hex));

            if(index != -1)
            {
                if(hex.priority < visiting[index].priority)
                {
                    visiting.RemoveAt(index);
                    visiting.Add(hex);
                    visiting.Sort((a, b) => a.priority.CompareTo(b.priority));
                }
            }
            else
            {
                visiting.Add(hex);
                visiting.Sort((a, b) => a.priority.CompareTo(b.priority));
            }
            
        }else if (!closed.Any(x => SameNode(x, hex)))
        {
            closed.Add(hex);
        }
    }
    // ================================

    // ================================
    // Poner casilla en closed
    // ================================
    protected static void AddToClosed(HexNode hex)
    {
        // Comprobamos por coordenadas con SameNode para evitar nodos duplicados en closed
        int index = closed.FindIndex(x => SameNode(x, hex));

        if (index != -1 && hex.priority < int.MaxValue)
        {
            if(hex.priority < closed[index].priority)
            {
                closed.RemoveAt(index);
                closed.Add(hex);
                closed.Sort((a, b) => a.priority.CompareTo(b.priority));
            }
            
        }else if (index == -1)
        {
            closed.Add(hex);
        }
    }
    // ================================

    // ================================
    // Sacar la casilla más prioritaria de visiting
    // ================================
    protected static HexNode PopVisiting()
    {
        HexNode hex = visiting[0];
        visiting.RemoveAt(0);
        visiting.Sort((a, b) => a.priority.CompareTo(b.priority));
        AddToClosed(hex);
        return hex;
    }
    // ================================

    // ================================
    // Obtener las coordenadas de los vecinos de un hexágono dado
    // ================================
    protected static List<HexCoordinates> GetNeighborsCoordinates(HexNode hex)
    {
        List<HexCoordinates> neighbors = new List<HexCoordinates> {};

        int[] directions = {0,1,2,3,4,5};

        foreach (int direction in directions)
        {
            neighbors.Add(hex.coordinates.GetNeighbor(direction));
        }
            
        return neighbors;
    }
    // ================================

    // ================================
    // Calcular el gasto de movimiento
    // ================================
    protected static int CalculateMovement(HexNode hex, Terrain terrain)
    {

        if (hex == null || terrain == null || troop == null){
            return 0;
        }
        

        int currentMovement = hex.currentMovementPoints;

        currentMovement -= terrain.MovementCost;

         if (troop.movementBonuses != null)
        {
            foreach(BonusMovementTerrain bonus in troop.movementBonuses)
            {
                if(terrain.Type == bonus.terrain)
                {
                    currentMovement -= bonus.value; //Mayor número = peor
                    break;
                }
            }
        }

        return currentMovement;
    }
    // ================================

    // ================================
    // Obtener el recorrido
    // ================================
    public static List<HexCoordinates> GetPath(HexNode node)
    {
        List<HexCoordinates> path = new List<HexCoordinates> {};
        while(node.parent != null)
        {
            if (gridManager.GetTerrain(node.coordinates).Type != HexTerrainType.TerrenoAgujeroDeGusano)
            {
                path.Add(node.coordinates);
            }
            
            node = node.parent;
        }
        return path;
    }

    // ================================
    // Ver si la casilla está ocupada
    // ================================
    public static bool CellIsOccupied(HexNode hex)
    {
        // Protección contra coordenadas nulas o fuera de rango
        if (hex == null || gridManager == null) return true;

        HexCell cell = gridManager.GetCell(hex.coordinates);
        if (cell == null) return true;

        return cell.IsOccupied;
    }
    // ================================

    protected static bool SameNode(HexNode a, HexNode b)
    {
        return a.coordinates.Q == b.coordinates.Q &&
            a.coordinates.R == b.coordinates.R;
    }

    // ================================
    // Cosas para lo de animar el camino de la IA porque patata
    // ================================
    public static List<HexCoordinates> GetEndPath(HexGridManager newGridManager, Troop newTroop, HexCoordinates endCoordinates, TacticalInfluenceManager newInfluenceMap, int strategy)
    {
        List<HexCoordinates> path = new List<HexCoordinates> {};
        List<HexNode> validNodes = PathfindingDijkstra.GetValidNodes(newGridManager, newTroop, newInfluenceMap, strategy);
        foreach(HexNode node in validNodes)
        {
            if(node.coordinates.Q == endCoordinates.Q && node.coordinates.R == endCoordinates.R)
            {
                path = GetPath(node);
                break;
            }
        }
        return path;
    }

    // ================================
    // Cosas para la prioridad con los mapas de influencia
    // ================================
    /*
    Los números de las estrategias significan:
    1-Todos los mapas
    2-El mapa de seguridad
    3-El mapa de estructuras
    4-El mapa de aliados
    5-El mapa de enemigos
    */
    protected static float GetInfluencePriority(HexCoordinates coordinates, TacticalInfluenceManager inflenceMap)
    {
        float priority = 0;

        // Comprobamos que influenceMap exista antes de consultar la influencia
        if (influenceMap == null)
        {
            return priority;
        }

        float influence;
        switch(strategy){
            case 1:
                influence = influenceMap.GetAllInfluence(gridManager, coordinates, troop);
                break;
            case 2:
                influence = influenceMap.GetSecurityInfluence(gridManager, coordinates, troop);
                break;
            case 3:
                influence = influenceMap.GetStructureInfluence(gridManager, coordinates, troop);
                break;
            case 4:
                influence = influenceMap.GetAlliedInfluence(gridManager, coordinates, troop);
                break;
            case 5:
                influence = influenceMap.GetEnemyInfluence(gridManager, coordinates, troop);
                break;
            default:
                influence = 0;
                Debug.Log("No se ha encontrado estategia, el valor está fuera de rango");
                break;
        }

        influence = Mathf.Abs(influence);
        priority -= influence;

        if(priority == -Mathf.Infinity)
        {
            priority = Mathf.Infinity;
        }

        return priority;
    }
}