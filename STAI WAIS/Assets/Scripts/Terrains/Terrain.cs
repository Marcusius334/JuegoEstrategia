using UnityEngine;
[System.Serializable]

public class Terrain //terrain NO puede ser MONOBEHAVIOR
{
    public HexTerrainType Type;
    public int MovementCost;
    public int DefenseBonus;
    public Color TerrainColor; //M�s adelante habr�a que cambiarlo por el sprite correspondiente a cada terreno
    public Sprite TerrainSprite {  get;private set; }

    //Constructor
    public Terrain(HexTerrainType type, int movementCost, int defenseBonus, Color terrainColor, Sprite terrainSprite) 
    {
        Type = type;
        MovementCost = movementCost;
        DefenseBonus = defenseBonus;
        TerrainColor = terrainColor; //m�s adelante el color deber� ser un sprite
        TerrainSprite = terrainSprite;
    }
}
