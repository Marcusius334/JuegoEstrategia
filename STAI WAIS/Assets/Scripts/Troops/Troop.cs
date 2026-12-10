using System.Collections.Generic;
using System.Collections;
using UnityEngine;

// ================================
//Cosas de los terrenos especiales
// ================================

//distincion de tropa
public enum TroopType
{
    AoInterceptor,
    BoAvanzado,
    YoBombardero,
    XoCaza,
    MartilloODefensor,
    UoPhantom,
    EoStrike
}

//distincion de categoria 
public enum UnitCategory
{
    Nave,
    Edificio
}

//faccion
public enum Faction{
    Rebeldes,
    Imperio
}

[System.Serializable]
public struct BonusMovementTerrain
{
    public HexTerrainType terrain;
    public int value;
}
[System.Serializable]
public struct BonusDefenseTerrain
{
    public HexTerrainType terrain;
    public int value;
}
[System.Serializable]
public struct BonusDamageTroop
{
    public bool allShips;
    public bool allBuildings;
    public TroopType targetType;
    public int extraDamage;
}
[System.Serializable]
public struct SkinFaction
{
    public Faction faction;
    public string factionTroopName; 
    [TextArea] public string factionDescription; 
    public Sprite sprite;
}
// ================================

public class Troop : MonoBehaviour
{
    private LocalTroopAI localAI;

    protected virtual LocalTroopAI CrearArbolLocal()
    {
        return new LocalTroopAI(this, 0.30f, 0.5f, range, 1f);
    }

    private LocalTroopAI ObtenerIALocal()
    {
        if (localAI == null) localAI = CrearArbolLocal();
        return localAI;
    }

    public void RecibirOrdenIA(OrdenIA orden)
    {
        if (owner is AIPlayer) ObtenerIALocal().RecibirOrden(orden);
    }

    public void EjecutarMovimientoIA(HexGridManager grid, TacticalInfluenceManager maps)
    {
        if (owner is AIPlayer) ObtenerIALocal().Mover(grid, maps);
    }

    public void EjecutarAtaqueIA(HexGridManager grid, TacticalInfluenceManager maps)
    {
        if (owner is AIPlayer) ObtenerIALocal().Atacar(grid, maps);
    }

    public HexCell currentCell;
    public Player owner;

    [Header("Mapas de influencia")]
    public TacticalInfluenceManager influenceManager; //Este es el GESTOR que contiene los 3 mapas de influencia. Se accede a los mapas Globales a traves del Gestor

    [Header("Tipo y Ventajas")]
    public UnitCategory category = UnitCategory.Nave;
    public TroopType troopType;
    public BonusDamageTroop[] damageBonuses;

    [Header("Estadísticas")]
    public int attack;
    public int maxhp;
    public int hp;
    public int velocity;
    public int extradmg;
    public int range;

    [Header("Estados")]
    private bool seHaMovido;
    private bool haAtacado;

    [Header("Terrenos especiales")]
    public BonusMovementTerrain[] movementBonuses;
    public BonusDefenseTerrain[] defenseBonuses;
    public HexTerrainType[] impassableTerrains;

    [Header("Costes de construcción")]
    public int creditos;
    public int chatarra;
    public int tritio;
    public int cristales;

    [Header("Detalles de las tropas")]
    public new string name;
    public string descripcion;


    [Header("Apariencia por Bando")]
    public Sprite impSprite;
    private SpriteRenderer spriteRenderer;
    public SkinFaction[] factionSkins;

    [Header("Estructuras donde se puede construir")]
    public StructureTpe[] estructurasConstruibles;

    [Header("GridManager")]
    private HexGridManager gridManager;

    [Header("Barra de vida")]
    public HealthBar healthBar;

    [Header("Tiempo entre movimientos")]
    public float movementTime = 0.2f;

    void Awake()
    {
        influenceManager = FindAnyObjectByType<TacticalInfluenceManager>();
        gridManager = FindAnyObjectByType<HexGridManager>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        healthBar = GetComponentInChildren<HealthBar>();

        //Rotamos para direccionarla a la base enemiga:
        transform.rotation = Quaternion.Euler(0f, 0f, -90f);

        //Inicializamos los estados:
        seHaMovido = false;
        haAtacado = false;
    } 

    /* public virtual void ApplyFactionSkin(Faction playerFaction)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (factionSkins == null) return;

        Debug.Log("Cambiando Skin");

        foreach (var skin in factionSkins)
        {
            if (skin.faction == playerFaction)
            {
                // Cambiar sprite
                if (spriteRenderer != null && skin.sprite != null)
                    spriteRenderer.sprite = skin.sprite;

                // Cambiar nombre si se ha definido uno para esta facción
                if (!string.IsNullOrEmpty(skin.factionTroopName))
                    name = skin.factionTroopName;

                // Cambiar descripción si se ha definido una para esta facción
                if (!string.IsNullOrEmpty(skin.factionDescription))
                    descripcion = skin.factionDescription;

                break;
            }
        }
    } */


    /////////////////////////////////////
    /// FACCIONES Y SKINS
    ///////////////////////////////////
    public virtual void ChangeSkin()
    {
        if (impSprite == null) return;

        spriteRenderer.sprite = impSprite; 
        spriteRenderer.flipY = true;
    }

    public SkinFaction GetFactionSkin(Faction playerFaction)
    {
        if (factionSkins != null)
        {
            foreach (var skin in factionSkins)
            {
                if (skin.faction == playerFaction)
                {
                    return new SkinFaction
                    {
                        faction = playerFaction,
                        factionTroopName = !string.IsNullOrEmpty(skin.factionTroopName) ? skin.factionTroopName : name,
                        factionDescription = !string.IsNullOrEmpty(skin.factionDescription) ? skin.factionDescription : descripcion,
                        sprite = skin.sprite
                    };
                }
            }
        }

        // Si no tiene skin configurada para esa facción, devuelve los datos base
        return new SkinFaction
        {
            faction = playerFaction,
            factionTroopName = name,
            factionDescription = descripcion,
            sprite = spriteRenderer != null ? spriteRenderer.sprite : null
        };
    }

    

    // ==========================================
    // SISTEMA DE COMBATE Y DAÑO POR TIPO
    // ==========================================

    public virtual int CalculateDamageAgainst(Troop target)
    {
        int totalDamage = attack;

        if (damageBonuses != null)
        {
            foreach (var bonus in damageBonuses)
            {
                //naves
                if (bonus.allShips && target.category == UnitCategory.Nave)
                {
                    totalDamage += bonus.extraDamage;
                }//edific
                else if (bonus.allBuildings && target.category == UnitCategory.Edificio)
                {
                    totalDamage += bonus.extraDamage;
                }//nave concreta
                else if (!bonus.allShips && !bonus.allBuildings && bonus.targetType == target.troopType)
                {
                    totalDamage += bonus.extraDamage;
                }
            }
        }

        int terrainDefense = target.GetCurrentTerrainDefense();
        totalDamage = Mathf.Max(1, totalDamage - terrainDefense);

        return totalDamage;
    }
    public virtual int CalculateDamageAgainst(BasePrincipal target)//para las naves principales
    {
        int totalDamage = attack;

        if (damageBonuses != null)
        {
            foreach (var bonus in damageBonuses)
            {
                // Las bases principales cuentan como edificios.
                if (bonus.allBuildings)
                {
                    totalDamage += bonus.extraDamage;
                }
            }
        }

        return Mathf.Max(1, totalDamage);
    }
    public virtual void Attack(Troop target)
    {
        if (haAtacado || hp <= 0 || target == null || target.hp <= 0 || target.owner == this.owner ||
            currentCell == null || target.currentCell == null ||
            currentCell.Coordinates.DistanceTo(target.currentCell.Coordinates) > range) return;

        int finalDamage = CalculateDamageAgainst(target);
        Debug.Log($"{name} ataca a {target.name} causando {finalDamage} de daño.");

        //Declaramos que la tropa ya ha atacado:
        haAtacado = true;
        seHaMovido = true;
        
        target.TakeDamage(finalDamage);
    }
    public virtual void Attack(BasePrincipal target) //para las naves principales
    {
        if (haAtacado || hp <= 0 || target == null || target.VidaActual <= 0 || target.Propietario == owner ||
            currentCell == null || target.CasillaActual == null ||
            currentCell.Coordinates.DistanceTo(target.CasillaActual.Coordinates) > range)
            return;

        int finalDamage = CalculateDamageAgainst(target);

        Debug.Log($"{name} ataca a la base principal de {target.Propietario.name} causando {finalDamage} de daño.");

        // Declaramos que la tropa ya ha atacado:
        haAtacado = true;
        seHaMovido = true;

        target.RecibirDaño(finalDamage);
    }
    public virtual void TakeDamage(int amount)
    {
        hp -= amount;
        hp = Mathf.Max(0, hp);
        if (healthBar != null)
            healthBar.UpdateHealth(hp, maxhp);

        if (hp <= 0)
        {
            Die();
        }
    }
    protected virtual void Die()
    {
        if (currentCell != null) currentCell.ClearOccupant(this);
        if (owner is HumanPlayer human) human.EliminarTropa(this);
        Destroy(gameObject);
    }
    public int GetCurrentTerrainDefense()
    {
        if (currentCell == null || defenseBonuses == null) return 0;

        foreach (var def in defenseBonuses)
        {
            if (def.terrain == currentCell.TerrainType)
                return def.value;
        }
        return 0;
    }

    private void OnDestroy()
    {
        // Liberar la casilla si la tropa es destruida
        if (currentCell != null)
            currentCell.ClearOccupant(this);
    }
    public bool Initialize(HexCell startingCell, Player troopOwner)
    {
        if (startingCell == null)
        {
            Debug.LogError("No se puede crear la tropa: la casilla inicial es nula.");
            Destroy(gameObject);
            return false;
        }

        //HAY QUE COMPROBAR SI LA TROPA SE PUEDE PONER EN ESE TERRENO DE LA CASILLA ELEJIDA
        if (!TerrenoValido(startingCell))
        {
            Debug.Log("No se puede crear la tropa seleccionada en ese tipo de terreno");
            currentCell = null;
            Destroy(gameObject);
            return false;
        }

        //TAMBIÉN HAY QUE COMPROBAR QUE LA TROPA SE PUEDA PONER EN UNA TROPA ADJACENTE A LA ESTACIÓN DE COMPRA
        //BÁSICAMENTE PARA QUE NO SE PUEDA PONER EN CUALQUIER PARTE DEL MAPA POR LA CARA

        // Liberar una posible casilla anterior
        if (currentCell != null)
            currentCell.ClearOccupant(this);

        // Comprobar si la nueva casilla está libre
        if (!startingCell.TrySetOccupant(this))
        {
            Debug.LogWarning("No se puede crear una tropa: la casilla está ocupada.");
            currentCell = null;
            Destroy(gameObject);
            return false;
        }

        currentCell = startingCell;
        owner = troopOwner;
        if (healthBar != null)
            healthBar.UpdateHealth(hp, maxhp);

        transform.position = currentCell.transform.position;

        

        Debug.Log("Tropa creada en " + currentCell.Coordinates);

        //Consumimos los materiales:    
        owner.creditos -= creditos;
        owner.chatarra -= chatarra;
        owner.tritio -= tritio;
        owner.cristal -= cristales;

        return true;
    }

    // ==========================================
    // MOVIMIENTO
    // ==========================================
    public void MovePath(List<HexCell> path, HexGridManager hexGridManager)
    {
        StartCoroutine(MoveTroop(path, hexGridManager));
    }

    IEnumerator MoveTroop(List<HexCell> path, HexGridManager hexGridManager)
    {
        HexCell end = path[0];
        path.Reverse();
        foreach(HexCell hex in path)
        {
            transform.position = hex.transform.position;
            Debug.Log("posicion tropa " + hex.Coordinates);
            yield return new WaitForSeconds(movementTime);
        }

        MoveToCell(end, gridManager);
    }

    public void MoveToCell(HexCell targetCell, HexGridManager hexGridManager)
    {

        if (seHaMovido || hp <= 0) return;
        if (currentCell == null || targetCell == null)
        {
            Debug.LogWarning("Movimiento imposible: no existe una casilla válida.");
            return;
        }

        if (!TerrenoValido(targetCell))
        {
            Debug.Log("No se puede mover la tropa a ese terreno");
            return;
        }

        //Comprobar que la casilla sea válida
        List<HexCoordinates> validPositions = PathfindingDijkstra.GetValidPositions(hexGridManager, this, influenceManager, 1);//targetCell.Coordinates,
        if (!validPositions.Contains(targetCell.Coordinates))
        {
            Debug.Log("Movimiento inválido: la casilla está demasiado lejos.");
            return;
        }

        // Guardar la casilla anterior
        HexCell previousCell = currentCell;

        //No casilla anterior
        if(targetCell == previousCell)
        {
            return;
        }

        // La casilla real de llegada es la salida si se usa un agujero de gusano.
        HexCell arrival = targetCell;
        if (targetCell.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano)
        {
            arrival = targetCell.destino;
            if (arrival == null || arrival == previousCell || !TerrenoValido(arrival)) return;
        }
        if (arrival.HasStructure || arrival.esBasePrincipal || !arrival.TrySetOccupant(this)) return;
        previousCell.ClearOccupant(this);
        currentCell = arrival;
        transform.position = arrival.transform.position;

        Debug.Log("Tropa movida a " + currentCell.Coordinates);

        //Declaramos que la tropa ya se ha movido:
        seHaMovido = true;
        owner.ActualizarMapasInfluencia();
    }
    private bool TerrenoValido(HexCell casilla)
    {
        if (impassableTerrains != null)
        {
            foreach (HexTerrainType terrenoNoValido in impassableTerrains)
            {
                if (terrenoNoValido == casilla.TerrainType)
                {
                    return false;
                }
            }
        }
        return true;
    }
    // ==========================================
    // ESTADOS?
    // ==========================================
    public bool EstadoMovimiento()
    {
        return seHaMovido;
    }
    public bool EstadoAtaque()
    {
        return haAtacado;
    }
    public void ReiniciarEstado()
    {
        seHaMovido = false;
        haAtacado = false;
    }


    // ==========================================
    // MAPAS INFLUENCIA
    // ==========================================
    public float CalculateMilitaryStrength() 
    {
        if (maxhp <= 0 || hp <= 0) return 0f;

        //Ataque daño adicional
        float offensivePower = attack + extradmg;
        //Influencia del alcance 
        float rangePower = range * 1.5f;
        //Movilidad
        float mobilityFactor = 1f + velocity / 20f;
        //Estado de salud
        float healthFactor = (float)hp / maxhp;
        //Defensa del terreno actual
        float defense = GetCurrentTerrainDefense();

        float defenseFactor = 1f + defense / 20f;

        float strength = (offensivePower + rangePower) * mobilityFactor * healthFactor * defenseFactor;

        return Mathf.Max(0f, strength);
    }
}

