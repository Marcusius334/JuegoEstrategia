using UnityEngine;

public class MilitaryInfluenceMap
{
    public InfluenceMap AlliedInfluence { get; private set; }
    public InfluenceMap EnemyInfluence { get; private set; }
    public MilitaryInfluenceMap() 
    {
        AlliedInfluence = new InfluenceMap();
        EnemyInfluence = new InfluenceMap();
    }
    public void Calculate(Player perspective, int radius, float decay, HexGridManager gridManager) 
    {
        AlliedInfluence.InitializeForGrid(gridManager);
        EnemyInfluence.InitializeForGrid(gridManager);
        if(gridManager == null || perspective == null) return;
   

        HexCell[] allCells = Object.FindObjectsByType<HexCell>(FindObjectsSortMode.None);

        Troop[] allTroops = Object.FindObjectsByType<Troop>(FindObjectsSortMode.None);

        foreach (Troop source in allTroops) 
        {
            if (source == null || source.currentCell == null || source.owner == null) continue;

            bool allied = source.owner.team == perspective.team;
            InfluenceMap targetMap = allied? AlliedInfluence : EnemyInfluence;

            //fuerza militar de la tropa
            float strength = source.CalculateMilitaryStrength();

            foreach (HexCell cell in allCells) 
            {
                if(cell == null) continue;

                int distance = source.currentCell.Coordinates.DistanceTo(cell.Coordinates);
                //Limitar el radio de influendia 
                if (distance > radius) continue;


                //DECAIMIENTO BASADO EN EL RADIO (Influencia inicial * (1- (distancia/ (Radio influenca + 1)))
                float distanceFactor = Mathf.Clamp01(1f - (float)distance / (radius + 1));
                //FORMULA DE CALCULO DE INFLUENCIA MILITAR: I = (A + E + R) * V * H * D
                // Donde:
                //A = Ataque de la tropa (attack)
                //E = daño adicional (extradmg)
                //R = influecia del alcance (range * K) donde K es configurable
                //v = factor de movilidad (1 + (velocity/20))
                //H = factor de salud (hp/maxhp)
                //D = factor defensivo (1 + (defense/K))
                float influence = strength * distanceFactor;




                targetMap.AddInfluence(cell.Coordinates, influence);
            }
        }
    }
}
