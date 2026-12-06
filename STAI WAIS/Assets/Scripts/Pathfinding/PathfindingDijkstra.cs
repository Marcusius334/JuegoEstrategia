using System.Collections.Generic;
using Unity.IO.LowLevel.Unsafe;
using Unity.VisualScripting;
using UnityEditor.Experimental.GraphView;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

public class PathfindingDijkstra : PathfindingManager
{
    // ================================
    // Realizar Dijkstra
    // ================================
    public static List<HexCoordinates> GetBestPosition(HexGridManager newGridManager, Troop newTroop, TacticalInfluenceManager newInfluenceMap)
    {
        var result = new List<HexCoordinates>();
        if (grid == null || unit == null || unit.currentCell == null) return result;
        var start = unit.currentCell.Coordinates;
        var costs = new Dictionary<HexCoordinates,int> { { start,0 } };
        var open = new List<HexCoordinates> { start };
        var closedSet = new HashSet<HexCoordinates>();
        while (open.Count > 0)
        {
            end = start;
        }

        List<HexCoordinates> path = GetPath(end);

        return path;
    }
    // ================================

    // ================================
    // Obtener posiciones validas con Dijkstra
    // ================================
    public static List<HexCoordinates> GetValidPositions(HexGridManager newGridManager, Troop newTroop, TacticalInfluenceManager newInfluenceMap)
    {
        //Iniciar el gridManager, tropa y el influence map
        gridManager = newGridManager;
        troop = newTroop;
        influenceMap = newInfluenceMap;

        visiting.Clear();
        closed.Clear();

        //Iniciar el primer nodo
        HexCoordinates coordinates = troop.currentCell.Coordinates;
        Terrain terrain = gridManager.GetTerrain(coordinates);
        float priority = CalculatePriority(coordinates);
        HexNode start = new HexNode(coordinates, priority, troop.velocity, null);
        AddToVisiting(start);

        CalculateDijkstra();

        List<HexCoordinates> validpositions = new List<HexCoordinates> {};
        foreach(HexNode hex in closed)
        {
            if (!CellIsOccupied(hex))
            {
                validpositions.Add(hex.coordinates);
            }
        }
        return validpositions;
    }
    // ================================

    // ================================
    // Obtener posiciones validas con Dijkstra
    // ================================
    public static List<HexNode> GetValidNodes(HexGridManager newGridManager, Troop newTroop, TacticalInfluenceManager newInfluenceMap)
    {
        //Iniciar el gridManager, tropa y el influence map
        gridManager = newGridManager;
        troop = newTroop;
        influenceMap = newInfluenceMap;

        visiting.Clear();
        closed.Clear();

        //Iniciar el primer nodo
        HexCoordinates coordinates = troop.currentCell.Coordinates;
        Terrain terrain = gridManager.GetTerrain(coordinates);
        float priority = CalculatePriority(coordinates);
        HexNode start = new HexNode(coordinates, priority, troop.velocity, null);
        AddToVisiting(start);

        CalculateDijkstra();

        List<HexNode> validpositions = new List<HexNode> {};
        foreach(HexNode hex in closed)
        {
            if (!CellIsOccupied(hex))
            {
                validpositions.Add(hex);
            }
        }
        return validpositions;
    }
    // ================================

    // ================================
    // Obtener la prioidad de una casilla
    // ================================
    public static float CalculatePriority(HexCoordinates coordinates)
    {
        float priority = 0;

        priority -= influenceMap.GetTroopInfluence(gridManager, coordinates, troop);

        if(priority == -Mathf.Infinity)
        {
            priority = Mathf.Infinity;
        }

        return priority;
    }
    // ================================

    // ================================
    // Calcular Dijkstra
    // ================================
    public static void CalculateDijkstra()
    {
        //Mientras hayan cosas en visiting
        while(visiting.Count > 0){
            //Sacar el nodo más prioritario de visiting y comprobar si le queda movimiento
            HexNode hex = PopVisiting();

            if (gridManager.GetTerrain(hex.coordinates).Type == HexTerrainType.TerrenoAgujeroDeGusano)
            {
                HexCell agujeroDeGusano1 = gridManager.GetCell(hex.coordinates);

                if (agujeroDeGusano1 == null || agujeroDeGusano1.destino == null) continue;
                HexCell agujeroDeGusano2 = agujeroDeGusano1.destino;


                HexNode hexGusano = new HexNode(agujeroDeGusano2.Coordinates, Mathf.Infinity, 0, hex);
                List<HexCoordinates> neighborsCoordinates = GetNeighborsCoordinates(hexGusano);
                foreach(HexCoordinates newCoordinate in neighborsCoordinates)
                {
                    costs[q] = cost;
                    if (!open.Contains(q)) open.Add(q);
                }
            }
        }
        return result;
    }
    // Distancia ponderada restante hasta cualquier casilla objetivo, aunque esté a varios turnos.
    // Se recorre el grafo al revés para calcularla una sola vez por orden local.
    public static Dictionary<HexCoordinates,int> GetStrategicDistances(HexGridManager grid, Troop unit,
        System.Func<HexCell,bool> isGoal)
    {
        var predecessors = new Dictionary<HexCoordinates,List<KeyValuePair<HexCoordinates,int>>>();
        var costs = new Dictionary<HexCoordinates,int>();
        var open = new List<HexCoordinates>();
        foreach (HexCell c in Object.FindObjectsByType<HexCell>(FindObjectsSortMode.None))
        {
            if (grid.GetCell(c.Coordinates) != c || (c != unit.currentCell && !Transitable(c,unit))) continue;
            if (isGoal(c)) { costs[c.Coordinates] = 0; open.Add(c.Coordinates); }
            for (int i=0;i<6;i++)
            {
                HexCell next = grid.GetCell(c.Coordinates.GetNeighbor(i));
                if (next != unit.currentCell && !Transitable(next,unit)) continue;
                if (next == null || next.Terrain == null) continue;
                int step = next.Terrain.MovementCost;
                if (unit.movementBonuses != null) foreach (BonusMovementTerrain bonus in unit.movementBonuses)
                    if (bonus.terrain == next.TerrainType) { step += bonus.value; break; }
                step = Mathf.Max(1,step);
                if (step > unit.velocity) continue;
                HexCell arrival = next.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano ? next.destino : next;
                if (arrival == null || arrival == c || (arrival != unit.currentCell && !Transitable(arrival,unit))) continue;
                // Penalizar aproximadamente el fin de turno al utilizar un agujero.
                if (arrival != next) step = Mathf.Max(step,unit.velocity);
                if (!predecessors.TryGetValue(arrival.Coordinates,out var edges))
                { edges = new List<KeyValuePair<HexCoordinates,int>>(); predecessors[arrival.Coordinates] = edges; }
                edges.Add(new KeyValuePair<HexCoordinates,int>(c.Coordinates,step));
            }
        }
        var closedSet = new HashSet<HexCoordinates>();
        while (open.Count > 0)
        {
            open.Sort((a,b) => costs[a].CompareTo(costs[b]));
            HexCoordinates p = open[0]; open.RemoveAt(0);
            if (!closedSet.Add(p) || !predecessors.TryGetValue(p,out var edges)) continue;
            foreach (var edge in edges)
            {
                if (closedSet.Contains(edge.Key)) continue;
                int cost = costs[p] + edge.Value;
                if (!costs.TryGetValue(edge.Key,out int old) || cost < old)
                { costs[edge.Key] = cost; if (!open.Contains(edge.Key)) open.Add(edge.Key); }
            }
        }
        return costs;
    }

    private static bool Transitable(HexCell c,Troop t)
    {
        if (c == null || c.Terrain == null || c.IsOccupied || c.HasStructure || c.esBasePrincipal) return false;
        return t.impassableTerrains == null || System.Array.IndexOf(t.impassableTerrains,c.TerrainType) < 0;
    }
    public static HexCoordinates GetBestPosition(HexGridManager grid,Troop unit,TacticalInfluenceManager maps)
    {
        HexCoordinates best = unit.currentCell.Coordinates;
        float score = float.MinValue;
        foreach (HexCoordinates p in GetValidPositions(grid,unit,maps))
        {
            HexCell c = grid.GetCell(p);
            HexCoordinates final = c.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano ? c.destino.Coordinates : p;
            float value = maps == null ? 0 : maps.GetTroopInfluence(grid,final,unit);
            if (!float.IsInfinity(value) && value > score) { score = value; best = p; }
        }
        return best;
    }
    // ================================



    //====================================
    //COSAS QUE HACEN COSAS
    //===================================
    // Distancia ponderada restante hasta cualquier casilla objetivo, aunque esté a varios turnos.
    // Se recorre el grafo al revés para calcularla una sola vez por orden local.
    public static Dictionary<HexCoordinates,int> GetStrategicDistances(HexGridManager grid, Troop unit, System.Func<HexCell,bool> isGoal)
    {
        var predecessors = new Dictionary<HexCoordinates,List<KeyValuePair<HexCoordinates,int>>>();
        var costs = new Dictionary<HexCoordinates,int>();
        var open = new List<HexCoordinates>();
        foreach (HexCell c in UnityEngine.Object.FindObjectsByType<HexCell>(FindObjectsSortMode.None))
        {
            if (grid.GetCell(c.Coordinates) != c || (c != unit.currentCell && !Transitable(c,unit))) continue;
            if (isGoal(c)) { costs[c.Coordinates] = 0; open.Add(c.Coordinates); }
            for (int i=0;i<6;i++)
            {
                HexCell next = grid.GetCell(c.Coordinates.GetNeighbor(i));
                if (next != unit.currentCell && !Transitable(next,unit)) continue;
                if (next == null || next.Terrain == null) continue;
                int step = next.Terrain.MovementCost;
                if (unit.movementBonuses != null) foreach (BonusMovementTerrain bonus in unit.movementBonuses)
                    if (bonus.terrain == next.TerrainType) { step += bonus.value; break; }
                step = Mathf.Max(1,step);
                if (step > unit.velocity) continue;
                HexCell arrival = next.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano ? next.destino : next;
                if (arrival == null || arrival == c || (arrival != unit.currentCell && !Transitable(arrival,unit))) continue;
                // Penalizar aproximadamente el fin de turno al utilizar un agujero.
                if (arrival != next) step = Mathf.Max(step,unit.velocity);
                if (!predecessors.TryGetValue(arrival.Coordinates,out var edges))
                { edges = new List<KeyValuePair<HexCoordinates,int>>(); predecessors[arrival.Coordinates] = edges; }
                edges.Add(new KeyValuePair<HexCoordinates,int>(c.Coordinates,step));
            }
        }
        var closedSet = new HashSet<HexCoordinates>();
        while (open.Count > 0)
        {
            open.Sort((a,b) => costs[a].CompareTo(costs[b]));
            HexCoordinates p = open[0]; open.RemoveAt(0);
            if (!closedSet.Add(p) || !predecessors.TryGetValue(p,out var edges)) continue;
            foreach (var edge in edges)
            {
                if (closedSet.Contains(edge.Key)) continue;
                int cost = costs[p] + edge.Value;
                if (!costs.TryGetValue(edge.Key,out int old) || cost < old)
                { costs[edge.Key] = cost; if (!open.Contains(edge.Key)) open.Add(edge.Key); }
            }
        }
        return costs;
    }

    private static bool Transitable(HexCell c,Troop t)
    {
        if (c == null || c.Terrain == null || c.IsOccupied || c.HasStructure || c.esBasePrincipal) return false;
        return t.impassableTerrains == null || System.Array.IndexOf(t.impassableTerrains,c.TerrainType) < 0;
    }
}
