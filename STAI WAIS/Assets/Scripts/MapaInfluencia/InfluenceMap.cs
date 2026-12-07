using UnityEngine;
using System.Collections.Generic;

public class InfluenceMap 
{
    //Diccionario que almacena la influencia de cada casilla
    private Dictionary<HexCoordinates, float> influenceValues = new Dictionary<HexCoordinates, float>();

    //Inicializa el mapa en todas las casillas a 0
    public void InitializeForGrid(HexGridManager gridManager)
    {
        Clear();

        if (gridManager == null)
        {
            Debug.LogError("InfluenceMap: GridManager es null.");
            return;
        }

        HexCell[] cells = Object.FindObjectsByType<HexCell>(
            FindObjectsSortMode.None
        );

        foreach (HexCell cell in cells)
        {
            if (cell == null) continue;

            SetInfluence(cell.Coordinates, 0f);
        }
    }


    //asignar una incluencia a una casilla
    public void SetInfluence(HexCoordinates coordinates, float value) {influenceValues[coordinates] = value;}
    //obtener la influencia de una casilla
    public float GetInfluence(HexCoordinates coordinates) 
    {
        if (influenceValues.TryGetValue(coordinates, out float value)) { return value; }
        return 0f;
    }

    //Sumar influencia a una casilla
    public void AddInfluence(HexCoordinates coordinates, float value) 
    {
        float currentValue = GetInfluence(coordinates);
        SetInfluence(coordinates, currentValue + value);
    }
    public bool HasInfluence(HexCoordinates coordinates) { return influenceValues.ContainsKey(coordinates); }
    public int GetStoredCellCount() {return influenceValues.Count;}
    //Eliminar todos los valores del mapa
    public void Clear() {influenceValues.Clear();}

    
}
