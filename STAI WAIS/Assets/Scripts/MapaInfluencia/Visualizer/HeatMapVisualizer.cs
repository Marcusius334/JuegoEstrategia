using UnityEngine;
using System.Collections.Generic;

public class HeatMapVisualizer : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TacticalInfluenceManager influenceManager;

    [Header("Gradiente")]
    [SerializeField] private Gradient heatGradient;

    private InfluenceMap currentMap;
    private HexCell[] cells;

    private void Awake()
    {
        cells = FindObjectsByType<HexCell>(FindObjectsSortMode.None);
        if(influenceManager == null) 
        {
            influenceManager = FindFirstObjectByType<TacticalInfluenceManager>();
        }
    }
    public void ShowHeatMap(InfluenceMap map) 
    {
        if(map == null) return;

        currentMap = map;
        if (cells == null || cells.Length == 0)
            cells = FindObjectsByType<HexCell>(FindObjectsSortMode.None);

        //Calcular mínimo y máximo 
        float minValue = float.MaxValue;
        float maxValue = float.MinValue; 
        foreach(HexCell cell in cells) 
        {
            if (cell == null) continue;
            float value = map.GetInfluence(cell.Coordinates);
            if(value < minValue)
                minValue = value;
            if(value > maxValue)
                maxValue = value;
        }
        //Evitar division por cero o rango nulo
        if(minValue == float.MaxValue)
            return;
        if (Mathf.Approximately(minValue, maxValue)) 
        {
            minValue -= 0.5f;
            maxValue += 0.5f;
        }
        //Aplicar el gradiente
        foreach (HexCell cell in cells) 
        {
            if(cell == null) continue;
            float value = map.GetInfluence(cell.Coordinates);
            float normalizedValue = Mathf.InverseLerp(minValue, maxValue, value);
            Color color = heatGradient.Evaluate(normalizedValue);
            cell.SetHeatmapColor(color);
            cell.ShowInfluenceNumber(value);
        }
        
    }
    public void HideAllHeatmaps()
    {
        currentMap = null;

        if (cells == null) return;

        foreach (HexCell cell in cells)
        {
            if (cell != null) 
            {
                cell.HideHeatmap();
                cell.HideInfluenceNumber();
            }
        }
    }

    public void RefreshCurrentHeatMap()
    {
        if (currentMap != null)
        {
            ShowHeatMap(currentMap);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
