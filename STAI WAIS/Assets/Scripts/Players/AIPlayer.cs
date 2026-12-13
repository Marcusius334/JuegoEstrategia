using System.Collections.Generic;
using UnityEngine;

public class AIPlayer : Player
{
    [Header("Configuración")]
    public Troop troopPrefab;
    public List<Troop> availableTroopPrefabs = new List<Troop>();
    [SerializeField] private Structure baseStructure; // Compatibilidad con el Inspector anterior
    [SerializeField] private HexGridManager gridManager;
    [SerializeField] private TacticalInfluenceManager influenceManager;
    [Header("Tropas Activas")]
    public List<Troop> myTroops = new List<Troop>();
    [SerializeField] private EstrategiaIA estrategiaActual;
    public EstrategiaIA EstrategiaActual => estrategiaActual;

    private Blackboard _blackboard;
    private BTNode _strategyTree, _constructionTree;
    private readonly Dictionary<Troop, OrdenIA> _globalPlan = new Dictionary<Troop, OrdenIA>();
    private readonly List<Troop> enemies = new List<Troop>();
    private readonly List<Structure> structures = new List<Structure>();
    private readonly Dictionary<ResourceType, int> income = new Dictionary<ResourceType, int>();
    private BasePrincipal ownBase, enemyBase;
    private Troop baseThreat;
    private bool turnPrepared;

    private void Start() { PrepararReferencias(); }
    public void SetBaseStructure(Structure structure) { baseStructure = structure; }

    private bool PrepararReferencias()
    {
        if (gridManager == null) gridManager = FindFirstObjectByType<HexGridManager>();
        if (influenceManager == null) influenceManager = FindFirstObjectByType<TacticalInfluenceManager>();
        if (_blackboard == null)
        {
            _blackboard = new Blackboard();
            BuildBehaviorTrees();
        }
        if (gridManager != null && influenceManager != null) return true;
        Debug.LogError("IA: faltan HexGridManager o TacticalInfluenceManager.");
        return false;
    }

    private BTNode RamaEstrategia(System.Func<bool> condicion, EstrategiaIA estrategia)
    {
        return new Sequence(new List<BTNode> {
            new ConditionNode(condicion), new ActionNode(() => Elegir(estrategia))
        });
    }

    private NodeState Elegir(EstrategiaIA estrategia)
    {
        estrategiaActual = estrategia;
        return NodeState.Success;
    }

    private void BuildBehaviorTrees()
    {
        // Selector global: primera condición válida determina el objetivo estratégico.
        _strategyTree = new Selector(new List<BTNode> {
            RamaEstrategia(() => baseThreat != null, EstrategiaIA.Defender),
            RamaEstrategia(() => NecesitaRecursos() && HayObjetivosEconomicos(), EstrategiaIA.Recolectar),
            RamaEstrategia(() => FlotaDispersa(), EstrategiaIA.Reagruparse),
            RamaEstrategia(() => enemyBase != null && myTroops.Count >= 3 && Fuerza(myTroops) >= Fuerza(enemies), EstrategiaIA.Atacar),
            RamaEstrategia(HayObjetivosEconomicos, EstrategiaIA.Expandirse),
            new ActionNode(() => Elegir(EstrategiaIA.Atacar))
        });
        _constructionTree = new Selector(new List<BTNode> {
            new Sequence(new List<BTNode> {
                new ConditionNode(SeleccionarConstruccion), new ActionNode(Construir)
            }), new ActionNode(() => NodeState.Success)
        });
    }

    private void ActualizarEstado()
    {
        myTroops.Clear(); enemies.Clear(); structures.Clear(); income.Clear();
        ownBase = null; enemyBase = null; baseThreat = null;
        foreach (ResourceType r in System.Enum.GetValues(typeof(ResourceType))) income[r] = 0;
        foreach (Troop t in FindObjectsByType<Troop>(FindObjectsSortMode.None))
        {
            if (t == null || t.hp <= 0 || t.currentCell == null || t.owner == null) continue;
            if (t.owner == this) myTroops.Add(t); else enemies.Add(t);
        }
        myTroops.Sort((a,b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
        foreach (BasePrincipal b in FindObjectsByType<BasePrincipal>(FindObjectsSortMode.None))
        {
            if (b.CasillaActual == null || b.VidaActual <= 0 || b.Propietario == null) continue;
            if (b.Propietario == this) ownBase = b; else enemyBase = b;
        }
        foreach (Structure s in FindObjectsByType<Structure>(FindObjectsSortMode.None))
        {
            if (s.GetComponentInParent<HexCell>() == null) continue;
            s.ActualizarControl(); structures.Add(s);
            if (s.ControllingPLayer == this) income[s.ResourceProduced] += s.recursosPorTurno;
        }
        int nearest = int.MaxValue;
        if (ownBase != null)
            foreach (Troop e in enemies)
            {
                int d = e.currentCell.Coordinates.DistanceTo(ownBase.CasillaActual.Coordinates);
                if (d <= Mathf.Max(4, e.range + 1) && d < nearest) { nearest = d; baseThreat = e; }
            }
        influenceManager.RefreshMaps(this);
    }

    private bool NecesitaRecursos() => chatarra < 600 || creditos < 300 || tritio < 60 || cristal < 1;
    private bool HayObjetivosEconomicos() => structures.Exists(s => s.ControllingPLayer != this);
    private float Fuerza(List<Troop> list)
    {
        float value = 0;
        foreach (Troop t in list) value += t.attack * (float)t.hp / Mathf.Max(1, t.maxhp);
        return value;
    }
    private bool FlotaDispersa()
    {
        if (myTroops.Count < 3 || enemies.Count == 0) return false;
        int aisladas = 0;
        foreach (Troop t in myTroops)
            if (!myTroops.Exists(a => a != t && a.currentCell.Coordinates.DistanceTo(t.currentCell.Coordinates) <= 3)) aisladas++;
        return aisladas > myTroops.Count / 2 && Fuerza(myTroops) < Fuerza(enemies);
    }

    public void PerformConstructionPhase()
    {
        turnPrepared = false;
        if (!PrepararReferencias()) return;
        ActualizarEstado();
        foreach (Troop t in myTroops) t.ReiniciarEstado();
        turnPrepared = true;
        _blackboard.Clear();
        _strategyTree.Evaluate();
        _constructionTree.Evaluate(); // una construcción por turno, para nivelarlo y que no nos parta el culo
    }

    public void PerformMovementPhase()
    {
        if (!PrepararReferencias()) return;
        ActualizarEstado();
        if (!turnPrepared) foreach (Troop t in myTroops) t.ReiniciarEstado();
        _strategyTree.Evaluate();
        EvaluarEstrategiaGlobal();
        Debug.Log("IA Global: " + estrategiaActual);
        // Primero todas las naves reciben sus ordenes; despues actuan por su cuenta.
        foreach (Troop t in myTroops) t.RecibirOrdenIA(_globalPlan[t]);
        foreach (Troop t in myTroops) t.EjecutarMovimientoIA(gridManager, influenceManager);
    }

    public void PerformAttackPhase()
    {
        if (!PrepararReferencias()) return;
        // Las tropas conservan su orden. Cada arbol local decide el ataque que quiere hacer.
        foreach (Troop t in myTroops)
        {
            if (t == null || t.hp <= 0) continue;
            if (enemyBase != null && enemyBase.VidaActual <= 0) break;
            t.EjecutarAtaqueIA(gridManager, influenceManager);
        }
        turnPrepared = false;
    }

    private float PesoRecurso(ResourceType r)  // esto lo hice para que algunos recursos tengan máspesos que otros y decida a por cual ir
    {
        switch (r)
        {
            case ResourceType.Chatarra: return (chatarra < 600 ? 25 : 12) + (income[r] == 0 ? 15 : 0);
            case ResourceType.Creditos: return (creditos < 300 ? 22 : 10) + (income[r] == 0 ? 15 : 0);
            case ResourceType.Tritio: return (tritio < 60 ? 24 : 11) + (income[r] == 0 ? 18 : 0);
            default: return (cristal < 2 ? 35 : 14) + (income[r] == 0 ? 20 : 0);
        }
    }

    private int Vecinos(Structure s, bool aliados)
    {
        int count = 0;
        HexCell c = s.GetComponentInParent<HexCell>();
        for (int i = 0; i < 6; i++)
        {
            HexCell n = gridManager.GetCell(c.Coordinates.GetNeighbor(i));
            Troop t = n == null ? null : n.OccupyingTroop;
            if (t != null && t.hp > 0 && t.owner != null && (t.owner == this) == aliados) count++;
        }
        return count;
    }

    private bool Libre(HexCell c, Troop t)
    {
        if (c == null || c.Terrain == null || c.HasStructure || c.esBasePrincipal || (c.IsOccupied && c.OccupyingTroop != t)) return false;
        if (c.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano) return false;
        return t.impassableTerrains == null || System.Array.IndexOf(t.impassableTerrains, c.TerrainType) < 0;
    }

    private HexCell MejorVecina(HexCell centro, Troop t, HashSet<HexCoordinates> reserved)
    {
        HexCell best = null; float score = float.MinValue;
        for (int i = 0; i < 6; i++)
        {
            HexCell c = gridManager.GetCell(centro.Coordinates.GetNeighbor(i));
            if (!Libre(c,t) || reserved.Contains(c.Coordinates)) continue;
            float value = -t.currentCell.Coordinates.DistanceTo(c.Coordinates) * 35f + influenceManager.SecurityMap.GetInfluence(c.Coordinates) * .1f;
            if (value > score) { score = value; best = c; }
        }
        return best;
    }

    private void EvaluarEstrategiaGlobal()
    {
        _globalPlan.Clear();
        var reserved = new HashSet<HexCoordinates>();
        var assigned = new Dictionary<Structure, int>();
        // Mantener guarniciones existentes: la propiedad depende de la mayoria adyacente.
        foreach (Structure s in structures)
        {
            if (s.ControllingPLayer != this) continue;
            HexCoordinates p = s.GetComponentInParent<HexCell>().Coordinates;
            int needed = Mathf.Max(1, Vecinos(s, false) + 1);
            foreach (Troop t in myTroops)
            {
                if (needed <= 0) break;
                if (_globalPlan.ContainsKey(t) || t.hp < t.maxhp * .3f || t.currentCell.Coordinates.DistanceTo(p) != 1) continue;
                _globalPlan[t] = new OrdenIA(RolIA.Defender, t.currentCell.Coordinates, estructura:s);
                reserved.Add(t.currentCell.Coordinates); needed--;
            }
        }
        foreach (Troop t in myTroops)
        {
            if (_globalPlan.ContainsKey(t)) continue;
            HexCoordinates pos = t.currentCell.Coordinates;
            if (t.hp < t.maxhp * .3f)
            {
                _globalPlan[t] = new OrdenIA(RolIA.Retirada, ownBase != null ? ownBase.CasillaActual.Coordinates : pos);
                continue;
            }
            if (estrategiaActual == EstrategiaIA.Defender && baseThreat != null)
            {
                _globalPlan[t] = new OrdenIA(RolIA.CazarObjetivo, baseThreat.currentCell.Coordinates, baseThreat);
                continue;
            }
            if (estrategiaActual == EstrategiaIA.Reagruparse)
            {
                Troop anchor = myTroops[0];
                foreach (Troop a in myTroops) if (a.hp > anchor.hp) anchor = a;
                _globalPlan[t] = new OrdenIA(RolIA.Reagruparse, anchor.currentCell.Coordinates);
                continue;
            }
            Structure best = null; HexCell bestCell = null; float bestValue = float.MinValue;
            foreach (Structure s in structures)
            {
                if (s.ControllingPLayer == this) continue;
                assigned.TryGetValue(s, out int sent);
                int need = Mathf.Max(1, Vecinos(s,false) + 1 - Vecinos(s,true));
                if (sent >= need) continue;
                HexCell cell = MejorVecina(s.GetComponentInParent<HexCell>(), t, reserved);
                if (cell == null) continue;
                float score = s.recursosPorTurno * PesoRecurso(s.ResourceProduced) + s.StrategicValue * 5f
                    - Vecinos(s,false) * 120f - pos.DistanceTo(cell.Coordinates) * 35f
                    + influenceManager.SecurityMap.GetInfluence(cell.Coordinates) * .5f;
                if (score > bestValue) { best = s; bestCell = cell; bestValue = score; }
            }
            if (best != null && (estrategiaActual == EstrategiaIA.Recolectar || estrategiaActual == EstrategiaIA.Expandirse))
            {
                assigned.TryGetValue(best, out int sent); assigned[best] = sent + 1;
                reserved.Add(bestCell.Coordinates);
                _globalPlan[t] = new OrdenIA(RolIA.ConquistarRecurso, bestCell.Coordinates, estructura:best);
                continue;
            }
            if (enemyBase != null && (estrategiaActual == EstrategiaIA.Atacar || enemies.Count == 0))
            {
                _globalPlan[t] = new OrdenIA(RolIA.AtacarBase, enemyBase.CasillaActual.Coordinates, baseObjetivo:enemyBase);
                continue;
            }
            Troop target = null; float hunt = float.MinValue;
            foreach (Troop e in enemies)
            {
                float score = t.CalculateDamageAgainst(e) - pos.DistanceTo(e.currentCell.Coordinates) * 45f + (1f - (float)e.hp / Mathf.Max(1,e.maxhp)) * 300f;
                if (score > hunt) { target = e; hunt = score; }
            }
            _globalPlan[t] = target != null ? new OrdenIA(RolIA.CazarObjetivo,target.currentCell.Coordinates,target)
                : new OrdenIA(RolIA.Reagruparse, ownBase != null ? ownBase.CasillaActual.Coordinates : pos);
        }
    }

    private bool SeleccionarConstruccion()
    {
        var prefabs = new List<Troop>(availableTroopPrefabs ?? new List<Troop>());
        if (troopPrefab != null && !prefabs.Contains(troopPrefab)) prefabs.Add(troopPrefab);
        Troop best = null; HexCell cellBest = null; float bestScore = float.MinValue;
        foreach (Troop p in prefabs)
        {
            if (p == null || chatarra < p.chatarra || creditos < p.creditos || tritio < p.tritio || cristal < p.cristales) continue;
            bool elite = p.troopType == TroopType.UoPhantom || p.troopType == TroopType.EoStrike;
            if (elite && myTroops.Exists(t => t.troopType == p.troopType)) continue;
            var origins = new List<HexCell>();
            if (ownBase != null) origins.Add(ownBase.CasillaActual);
            if (!elite) foreach (Structure s in structures)
                if (s.ControllingPLayer == this && p.estructurasConstruibles != null && System.Array.IndexOf(p.estructurasConstruibles,s.StructureType) >= 0)
                    origins.Add(s.GetComponentInParent<HexCell>());
            foreach (HexCell origin in origins)
            for (int i = 0; i < 6; i++)
            {
                HexCell c = gridManager.GetCell(origin.Coordinates.GetNeighbor(i));
                if (!Libre(c,p)) continue;
                float score = p.attack * 2f + p.maxhp * .5f + p.velocity * 20f;
                if (estrategiaActual == EstrategiaIA.Recolectar || estrategiaActual == EstrategiaIA.Expandirse) score += p.velocity * 80f - p.chatarra * .5f;
                if (estrategiaActual == EstrategiaIA.Defender) score += p.maxhp * .4f;
                score += influenceManager.SecurityMap.GetInfluence(c.Coordinates) * .1f;
                if (score > bestScore) { bestScore = score; best = p; cellBest = c; }
            }
        }
        if (best == null) return false;
        _blackboard.Set("SelectedTroopPrefab",best); _blackboard.Set("SpawnCell",cellBest);
        return true;
    }

    private NodeState Construir()
    {
        Troop p = _blackboard.Get<Troop>("SelectedTroopPrefab");
        HexCell c = _blackboard.Get<HexCell>("SpawnCell");
        if (p == null || c == null) return NodeState.Failure;
        Troop t = Instantiate(p);
        if (!t.Initialize(c,this)) return NodeState.Failure;
        if (faction == Faction.Imperio) t.ChangeSkin();
        myTroops.Add(t);
        return NodeState.Success;
    }
}
