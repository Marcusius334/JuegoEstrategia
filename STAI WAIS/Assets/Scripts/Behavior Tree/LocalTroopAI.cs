using System.Collections.Generic;
using UnityEngine;

// Una instancia por nave: no comparte Blackboard ni nodos con otras tropas.
public class LocalTroopAI
{
    private readonly Troop troop;
    private readonly Blackboard blackboard = new Blackboard();
    private readonly BTNode movementTree, attackTree;
    private readonly float retreatHP, caution, basePreference;
    private readonly int preferredRange;
    private OrdenIA order;
    private HexGridManager grid;
    private TacticalInfluenceManager maps;
    private Troop[] enemies;

    public LocalTroopAI(Troop troop, float retreatHP, float caution, int preferredRange, float basePreference)
    {
        this.troop = troop; this.retreatHP = retreatHP; this.caution = caution;
        this.preferredRange = preferredRange; this.basePreference = basePreference;
        movementTree = new Selector(new List<BTNode> {
            new Sequence(new List<BTNode> {
                new ConditionNode(NecesitaRetirada), new ActionNode(Retirarse)
            }),
            new Sequence(new List<BTNode> {
                new ConditionNode(() => order != null), new ActionNode(IntentarOrden)
            }),
            new ActionNode(() => NodeState.Success) // quedarse en su posición
        });
        attackTree = new Selector(new List<BTNode> {
            new Sequence(new List<BTNode> { new ConditionNode(BuscarEnemigoLetal), new ActionNode(AtacarTropa) }),
            new Sequence(new List<BTNode> { new ConditionNode(BaseEnRango), new ActionNode(AtacarBase) }),
            new Sequence(new List<BTNode> { new ConditionNode(BuscarEnemigo), new ActionNode(AtacarTropa) }),
            new ActionNode(() => NodeState.Success)
        });
    }

    public void RecibirOrden(OrdenIA nueva) { order = nueva; }
    private void Preparar(HexGridManager gridManager, TacticalInfluenceManager influenceManager)
    {
        grid = gridManager; maps = influenceManager; blackboard.Clear();
        enemies = Object.FindObjectsByType<Troop>(FindObjectsSortMode.None);
        if (maps != null) maps.RefreshMaps(troop.owner);
    }
    public void Mover(HexGridManager gridManager, TacticalInfluenceManager influenceManager)
    {
        if (troop.EstadoMovimiento() || troop.hp <= 0 || troop.currentCell == null || gridManager == null) return;
        Preparar(gridManager,influenceManager); movementTree.Evaluate();
    }
    public void Atacar(HexGridManager gridManager, TacticalInfluenceManager influenceManager)
    {
        if (troop.EstadoAtaque() || troop.hp <= 0 || troop.currentCell == null) return;
        Preparar(gridManager,influenceManager); attackTree.Evaluate();
    }
    private bool EsEnemigo(Troop e) => e != null && e.hp > 0 && e.owner != null && e.owner != troop.owner && e.currentCell != null;
    private float Peligro(HexCell cell)
    {
        float danger = 0;
        foreach (Troop e in enemies)
            if (EsEnemigo(e) && e.currentCell.Coordinates.DistanceTo(cell.Coordinates) <= e.range)
                danger += e.CalculateDamageAgainst(troop); // aproximación con defensa actual
        return danger;
    }
    private bool NecesitaRetirada() => troop.hp < troop.maxhp * retreatHP ||
        Peligro(troop.currentCell) >= troop.hp || (order != null && order.Rol == RolIA.Retirada);

    private HexCell Llegada(HexCell c) => c.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano && c != troop.currentCell ? c.destino : c;
    private List<HexCell> Opciones()
    {
        var cells = new List<HexCell> { troop.currentCell };
        foreach (HexCoordinates p in PathfindingDijkstra.GetValidPositions(grid,troop,maps,2)) //la retirada debe priorizar la seguridad
        {
            HexCell c = grid.GetCell(p);
            if (c != null && Llegada(c) != null) cells.Add(c);
        }
        return cells;
    }
    private float Seguridad(HexCell c) => maps == null ? 0 : maps.SecurityMap.GetInfluence(c.Coordinates);
    private NodeState MoverA(List<HexCoordinates> c)
    {
        List<HexCell> path = new List<HexCell> {};
        foreach (HexCoordinates coordinate in c)
        {
            if (grid.CoordinateInWorld(coordinate))
            {
                path.Add(grid.GetCell(coordinate));
            }
        }
        if (path.Count == 0)
        {
            Debug.LogWarning("IA Local " + troop.name + ": camino vacío, mantiene posición.");
            return NodeState.Success;
        }
        if (path[0] == null || path[0] == troop.currentCell) return NodeState.Success;
        blackboard.Set("MoveDestination", c);
        troop.MovePath(path,grid);
        return troop.EstadoMovimiento() ? NodeState.Success : NodeState.Failure;
    }
    private NodeState Retirarse()
    {
        HexCell best = troop.currentCell; float score = float.MinValue;
        foreach (HexCell c in Opciones())
        {
            HexCell final = Llegada(c);
            float value = -Peligro(final) * 2f + Seguridad(final) * .2f;
            if (order != null && order.Rol == RolIA.Retirada) value -= final.Coordinates.DistanceTo(order.Destino) * 10f;
            if (value > score) { score = value; best = c; }
        }
        Debug.Log("IA Local " + troop.name + ": prioriza retirada/seguridad.");
        List<HexCoordinates> bestCoordinates = PathfindingManager.GetEndPath(grid, troop, best.Coordinates, maps, 1);
        return MoverA(bestCoordinates);
    }
    private float DistanciaObjetivo(HexCell c)
    {
        int distance = c.Coordinates.DistanceTo(order.Destino);
        if (order.Rol == RolIA.CazarObjetivo && EsEnemigo(order.Enemigo))
            distance = c.Coordinates.DistanceTo(order.Enemigo.currentCell.Coordinates);
        if (order.Rol == RolIA.CazarObjetivo || order.Rol == RolIA.AtacarBase)
            return Mathf.Abs(distance - Mathf.Clamp(preferredRange,1,Mathf.Max(1,troop.range)));
        if (order.Rol == RolIA.Reagruparse) return Mathf.Max(0,distance-2);
        return distance;
    }
    private NodeState IntentarOrden()
    {
        // La orden no obliga a entrar en una casilla letal ni a abandonar una guarnición segura.
        if ((order.Rol == RolIA.Defender || order.Rol == RolIA.ConquistarRecurso) && troop.currentCell.Coordinates.Equals(order.Destino)) return NodeState.Success;
        var distances = PathfindingDijkstra.GetStrategicDistances(grid,troop,c => DistanciaObjetivo(c) == 0f);
        HexCell best = troop.currentCell; float score = float.MinValue;
        foreach (HexCell c in Opciones())
        {
            HexCell final = Llegada(c);
            float danger = Peligro(final);
            if (c != troop.currentCell && danger >= troop.hp) continue;
            float remaining = distances.TryGetValue(final.Coordinates,out int cost) ? cost : DistanciaObjetivo(final) * 5f + 100f;
            float value = -remaining * 100f - danger * caution + Seguridad(final) * .04f;
            if (final.Terrain != null) value += final.Terrain.DefenseBonus * 5f;
            if (value > score) { score = value; best = c; }
        }
        if (best == troop.currentCell && !troop.currentCell.Coordinates.Equals(order.Destino))
            Debug.Log("IA Local " + troop.name + ": mantiene posición por alcance/seguridad.");


        //seguún el rol usa unos mapas u otros
        int strategy = 1;

        switch (order.Rol)
        {
            case RolIA.Retirada:
                strategy = 2;
                break;

            case RolIA.Reagruparse:
                strategy = 4;
                break;

            case RolIA.CazarObjetivo:
                strategy = 5;
                break;

            case RolIA.AtacarBase:
                strategy = 1;
                break;
        }

        List<HexCoordinates> bestCoordinates = PathfindingManager.GetEndPath(grid, troop, best.Coordinates, maps,strategy);
        return MoverA(bestCoordinates);
    }
    private bool SeleccionarEnemigo(bool lethal)
    {
        Troop best = null; float score = float.MinValue;
        foreach (Troop e in enemies)
        {
            if (!EsEnemigo(e) || troop.currentCell.Coordinates.DistanceTo(e.currentCell.Coordinates) > troop.range) continue;
            int damage = troop.CalculateDamageAgainst(e);
            if (lethal && damage < e.hp) continue;
            float value = Mathf.Min(damage,e.hp) + (damage >= e.hp ? 400 : 0);
            if (order != null && order.Enemigo == e) value += 150;
            if (value > score) { score = value; best = e; }
        }
        if (best == null) return false;
        blackboard.Set("TargetEnemy",best); return true;
    }
    private bool BuscarEnemigoLetal() => SeleccionarEnemigo(true);
    private bool BuscarEnemigo() => SeleccionarEnemigo(false);
    private bool BaseEnRango()
    {
        // Puede priorizar la base o preferir un enemigo según su tipo de nave.
        if (order == null || order.BaseObjetivo == null || order.BaseObjetivo.VidaActual <= 0) return false;
        BasePrincipal b = order.BaseObjetivo;
        if (b.CasillaActual == null || troop.currentCell.Coordinates.DistanceTo(b.CasillaActual.Coordinates) > troop.range) return false;
        if (SeleccionarEnemigo(false))
        {
            Troop e = blackboard.Get<Troop>("TargetEnemy");
            if (troop.CalculateDamageAgainst(b) * basePreference < troop.CalculateDamageAgainst(e)) return false;
        }
        return true;
    }
    private NodeState AtacarTropa()
    {
        troop.Attack(blackboard.Get<Troop>("TargetEnemy"));
        return troop.EstadoAtaque() ? NodeState.Success : NodeState.Failure;
    }
    private NodeState AtacarBase()
    {
        troop.Attack(order.BaseObjetivo);
        return troop.EstadoAtaque() ? NodeState.Success : NodeState.Failure;
    }
}
