using UnityEngine;

public class TacticalInfluenceManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private HexGridManager gridManager;
    [Header("Configuracion de influencia militar")]
    [SerializeField] private int influenceRadius = 4;
    [SerializeField] private float influenceDecay = 1f;

    [SerializeField] private HeatMapVisualizer heatMapVisualizer;

    [Header("Pesos de influencia")]
    [SerializeField] private float Vt = 1.5f;
    [SerializeField] private float Vo = 1f;

    //Mapas de Influencia
    public TerrainInfluenceMap TerrainMap { get; private set; }
    public MilitaryInfluenceMap MilitaryMap { get; private set; }
    public SecurityInfluenceMap SecurityMap { get; private set; }
    public StructureInfluenceMap StructureMap { get; private set; }

    private void Awake()
    {
        TerrainMap = new TerrainInfluenceMap();
        MilitaryMap = new MilitaryInfluenceMap();
        SecurityMap = new SecurityInfluenceMap();
        StructureMap = new StructureInfluenceMap();
        if (gridManager == null) gridManager = FindFirstObjectByType<HexGridManager>();
    }
    //Actualizar todos los mapas
    public void RefreshMaps(Player perspective) 
    {
        Debug.Log("REFRESH MAPS: m�todo ejecutado.");
        if (gridManager == null) 
        {
            Debug.LogError("No existe HexGridManager.");
            return;
        }
        if (perspective == null) 
        {
            Debug.LogError("Faltan referencias para actualizar los mapas.");
            return;
        }

        //1.Calcular influencia del terreno
        TerrainMap.Calculate(gridManager);
        //2.Calcular influencia militar;
        MilitaryMap.Calculate(perspective, influenceRadius, influenceDecay, gridManager);
        //3. Calcular seguridad
        SecurityMap.Calculate(MilitaryMap, gridManager);
        //Calcular recursos
        StructureMap.Calculate(influenceRadius, influenceDecay,gridManager);
        Debug.Log("Mapas de influencia actualizados correctamente.");
        
        
        //DebugInfluenceMapCounts();
        if (heatMapVisualizer != null)
        {
            heatMapVisualizer.RefreshCurrentHeatMap();
        }
    }
    /*//FUNCION DEBUG
    private void DebugInfluenceMapCounts()
    {
        HexCell[] cells =
            Object.FindObjectsByType<HexCell>(FindObjectsSortMode.None);

        Debug.Log(
            $"Casillas detectadas: {cells.Length} | " +
            $"Terreno: {TerrainMap.GetStoredCellCount()} | " +
            $"Aliadas: {MilitaryMap.AlliedInfluence.GetStoredCellCount()} | " +
            $"Enemigas: {MilitaryMap.EnemyInfluence.GetStoredCellCount()} | " +
            $"Seguridad: {SecurityMap.GetStoredCellCount()} | " +
            $"Estructuras: {StructureMap.GetStoredCellCount()}"
        );
    }*/

    //Esta función solo obtiene la influencia de las casillas para las tropas, es para reutilizar el código con el reste de mapas.
    //Lo comentado es lo que había antes
    public float GetTroopInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        //Obtener el value del GetInfluence, y si es distinto de 0 ponemos las cosas delas tropas
        /*float terrainInfluence = TerrainMap.GetInfluence(coordinates);
        float otherInfluence = SecurityMap.GetInfluence(coordinates) + StructureMap.GetInfluence(coordinates);*/

        float value = 0;//terrainInfluence * Vt + otherInfluence * Vo;

        /*float value = TerrainMap.GetInfluence(coordinates);
        value += SecurityMap.GetInfluence(coordinates);
        value += StructureMap.GetInfluence(coordinates);*/

        if (value != 0)
        {
            //Obtenemos la cell y el terreno a partir de las coordenadas con el gridManager
            HexCell cell = gridManager.GetCell(coordinates);
            Terrain terrain = cell.Terrain;

            //Los terrenos especiales imposibles de atravesar devuelven Mathf.Infinity
            foreach (HexTerrainType type in troop.impassableTerrains) 
            {
                if (terrain.Type == type) 
                {
                    return Mathf.Infinity;
                }
            }

            //Bonificaciones de movimiento de la tropa
            foreach (BonusMovementTerrain bonus in troop.movementBonuses) 
            {
                if (terrain.Type == bonus.terrain) 
                {
                    value -= bonus.value; //Cuanto mayor es la influencia + recomendable.Las penalizaciones de movimiento restan
                    break;
                }
            }

            //Bonificaciones defensivas de la tropa
            foreach (BonusDefenseTerrain bonus in troop.defenseBonuses)
            {
                if (terrain.Type == bonus.terrain)
                {
                    value += bonus.value; //Cuanto mayor es la influencia + recomendable. Los bonos de defensa suman
                    break;
                }
            }
        }
        return value;
    }

    //--------------------------------
    //COSAS PARA OBTENER MILITARY MAPS
    //--------------------------------
    //Obtiene el mapa de influencia de los aliados en 1 y enemigos en 0
    public InfluenceMap[] GetMilitaryInfluence(Player perspective)
    {
        InfluenceMap alliedMap = perspective? MilitaryMap.AlliedInfluence : MilitaryMap.EnemyInfluence;
        InfluenceMap enemyMap = !perspective? MilitaryMap.AlliedInfluence : MilitaryMap.EnemyInfluence;
        return new InfluenceMap[] {enemyMap, alliedMap};
    }

    //--------------------------------
    //FUNCIONES QUE DEVUELVEN VALORES EN POSICIONES DE DIFERENTES MAPAS, SUMANDO LAS TROPAS
    //DE MOMENTO TODAS LAS DEVOLUCIONES UTILIZAN TAMBIÉN EL DEL TERRENO
    //--------------------------------
    //Todos los mapas juntos (seguridad + estructuras)
    public float GetAllInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        float value = TerrainMap.GetInfluence(coordinates);
        value += SecurityMap.GetInfluence(coordinates);
        value += StructureMap.GetInfluence(coordinates);
        value += GetTroopInfluence(gridManager, coordinates, troop);
        return value;
    }

    //Seguridad
    public float GetSecurityInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        float value = TerrainMap.GetInfluence(coordinates);
        value += SecurityMap.GetInfluence(coordinates);
        value += GetTroopInfluence(gridManager, coordinates, troop);
        return value;
    }

    //Estructuras
    public float GetStructureInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        float value = TerrainMap.GetInfluence(coordinates);
        value += StructureMap.GetInfluence(coordinates);
        value += GetTroopInfluence(gridManager, coordinates, troop);
        return value;
    }

    //Aliados
    public float GetAlliedInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        float value = TerrainMap.GetInfluence(coordinates);
        value += (troop.owner? MilitaryMap.AlliedInfluence : MilitaryMap.EnemyInfluence).GetInfluence(coordinates);
        value += GetTroopInfluence(gridManager, coordinates, troop);
        return value;
    }

    //Enemigos
    public float GetEnemyInfluence(HexGridManager gridManager, HexCoordinates coordinates, Troop troop)
    {
        float value = TerrainMap.GetInfluence(coordinates);
        value += (!troop.owner? MilitaryMap.AlliedInfluence : MilitaryMap.EnemyInfluence).GetInfluence(coordinates);
        value += GetTroopInfluence(gridManager, coordinates, troop);
        return value;
    }

    
}
