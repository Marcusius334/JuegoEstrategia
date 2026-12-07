using UnityEngine;

public class HeatMapUIController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("Referencias")]
    [SerializeField] private HeatMapVisualizer visualizer;
    [SerializeField] private TacticalInfluenceManager influenceManager;

    public void MostrarInfluenciaAliada()
    {
        visualizer.ShowHeatMap(influenceManager.MilitaryMap.AlliedInfluence);
    }

    public void MostrarInfluenciaEnemiga()
    {
        visualizer.ShowHeatMap(influenceManager.MilitaryMap.EnemyInfluence);
    }

    public void MostrarSeguridad()
    {
        visualizer.ShowHeatMap(influenceManager.SecurityMap);
    }

    public void MostrarTerreno()
    {
        visualizer.ShowHeatMap(influenceManager.TerrainMap);
    }

    public void MostrarEstructuras()
    {
        visualizer.ShowHeatMap(influenceManager.StructureMap);
    }

    public void DesactivarHeatmap()
    {
        visualizer.HideAllHeatmaps();
    }
}
