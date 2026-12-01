using System.Collections.Generic;
using UnityEngine;

public class PathfindingDijkstra : PathfindingManager
{
    // Coste acumulado real, independiente de la conveniencia táctica de cada casilla.
    public static List<HexCoordinates> GetValidPositions(HexGridManager grid, Troop unit, TacticalInfluenceManager maps)
    {
        var result = new List<HexCoordinates>();
        if (grid == null || unit == null || unit.currentCell == null) return result;
        var start = unit.currentCell.Coordinates;
        var costs = new Dictionary<HexCoordinates,int> { { start,0 } };
        var open = new List<HexCoordinates> { start };
        var closedSet = new HashSet<HexCoordinates>();
        while (open.Count > 0)
        {
            open.Sort((a,b) => costs[a].CompareTo(costs[b]));
            HexCoordinates p = open[0]; open.RemoveAt(0);
            if (!closedSet.Add(p)) continue;
            if (!p.Equals(start)) result.Add(p);
            HexCell current = grid.GetCell(p);
            // Una entrada de agujero consume el resto del turno. Se devuelve la entrada,
            // Troop.MoveToCell se ocupa de la teletransportación.
            if (!p.Equals(start) && current.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano) continue;
            for (int i=0;i<6;i++)
            {
                HexCoordinates q = p.GetNeighbor(i);
                if (closedSet.Contains(q)) continue;
                HexCell next = grid.GetCell(q);
                if (!Transitable(next,unit)) continue;
                if (next.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano &&
                    (next.destino == null || next.destino == next || !Transitable(next.destino,unit))) continue;
                int step = next.Terrain.MovementCost;
                if (unit.movementBonuses != null) foreach (BonusMovementTerrain bonus in unit.movementBonuses)
                    if (bonus.terrain == next.TerrainType) { step += bonus.value; break; }
                int cost = costs[p] + Mathf.Max(1,step);
                if (cost > unit.velocity) continue;
                if (!costs.TryGetValue(q,out int old) || cost < old)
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
}
