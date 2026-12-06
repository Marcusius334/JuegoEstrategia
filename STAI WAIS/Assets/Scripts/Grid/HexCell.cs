
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

public class HexCell : MonoBehaviour //Representa cada hexágono individual que aparece en el tablero
{

    private HexGridManager grid;//Administrador del tablero
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer terrainVisualRenderer;

    [Header("Colores de la casilla")]//el ultimo digito es para la componente opacidad
    public Color normalColor = new Color(1f, 1f, 1f, 0.15f);
    public Color hoverColor = new Color(0f, 0f, 0f, 0.25f);
    public Color selectedColor = new Color(0f, 0f, 0f, 0.40f);

    private bool isSelected = false;
    private bool isHovered = false;

    // Identificar visualmente las casillas de las bases principales
    public bool esBasePrincipal = false;

    [SerializeField]
    private Color colorBasePrincipal = new Color(0.8f, 0.1f, 0.1f, 1f);
    private Transform tr;
    public HexCell destino; //Solo para agujeros de gusano.

    [SerializeField] private int coordinatesQ;
    [SerializeField]private int coordinatesR;
    [SerializeField] private HexTerrainType terrainType;

    public HexCoordinates Coordinates => new HexCoordinates(coordinatesQ, coordinatesR); //Guarda las coordenadas de la casilla
    public HexTerrainType TerrainType => terrainType;//guarda que terreno tiene la propia casilla
    public Terrain Terrain { get; private set; }

    // Tropa que ocupa actualmente esta casilla
    private Troop occupyingTroop;
    public Troop OccupyingTroop => occupyingTroop;

    private SpriteRenderer outline;
    private SpriteRenderer outlineAttack;

    // Comprobar si la casilla está ocupada
    public bool IsOccupied => occupyingTroop != null;

    //ESTRUCTURAS
    private Structure occupyingStructure;
    public Structure OccupyingStructure => occupyingStructure;
    public bool HasStructure => occupyingStructure != null;
    //Para saber si tiene alguna estructura cerca:
    public List<StructureTpe> listaEstructuras;
    public bool tieneBaseCerca = false;

    //MAPAS DE INFLUENCIA
    //[Header("Mapa de calor")]
    private SpriteRenderer heatmapOverlay;
    [Header("Número de influencia")]
    [SerializeField] private TMP_Text influenceNumber;

    



    void Awake()
    {
        outline = transform.GetChild(0).GetChild(0).GetComponent<SpriteRenderer>();
        outline.enabled = false;

        outlineAttack = transform.GetChild(0).GetComponent<SpriteRenderer>();
        outlineAttack.enabled = false;

        heatmapOverlay = transform.GetChild(1).GetComponent<SpriteRenderer>();
        heatmapOverlay.enabled = false;
    }

    // Intentar colocar una tropa en esta casilla
    public bool TrySetOccupant(Troop troop)
    {
        if (troop == null) return false;

        // Si otra tropa ya ocupa la casilla, no permitimos colocarla
        if (occupyingTroop != null && occupyingTroop != troop)
            return false;

        occupyingTroop = troop;
        return true;
    }

    // Liberar la casilla cuando una tropa se marcha
    public void ClearOccupant(Troop troop)
    {
        if (occupyingTroop == troop)
            occupyingTroop = null;
    }

    
    public void Initialize(HexGridManager gridManager, HexCoordinates coordinates)
    {
        grid = gridManager;
        coordinatesQ = coordinates.Q;
        coordinatesR = coordinates.R;

        name = $"Hex_{coordinates.Q}_{coordinates.R}"; //Nombre del objeto de Unity

        spriteRenderer = GetComponent<SpriteRenderer>();

        terrainVisualRenderer = transform.GetChild(3).GetComponent<SpriteRenderer>();

        terrainVisualRenderer.drawMode = SpriteDrawMode.Simple;
        terrainVisualRenderer.transform.localScale = Vector3.one;
        tr = GetComponent<Transform>();

        UpdateVisual();
    }

    private void OnMouseEnter()//cuando el ratón entra en la casilla
    {
        if (TurnsManager.EstaEnTransicion) return;

        isHovered = true;
        UpdateVisual();
    }

    private void OnMouseExit()//cuando el ratón sale de la casilla
    {
        if (TurnsManager.EstaEnTransicion) return;

        isHovered = false;
        UpdateVisual();
    }

    private void OnMouseDown()//Detectar los clics del ratón sobre las celdas
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // Hay algún botón que está encima de la casilla
            return;
        }

        if (TurnsManager.EstaEnTransicion) return;

        if (grid != null)
        {
            if (isSelected)
            {
                grid.DesSelectCell();
                //UpdateVisual();
                CameraController.targetFocusPosition = Vector3.zero;
            }
            else
            {
                grid.SelectCell(this);
                Debug.Log("Se ha seleccionado");
                //UpdateVisual();
                CameraController.targetFocusPosition = tr.position;
            }
        }
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null || Terrain == null) return;

        // Mantener el sprite correspondiente al terreno
        terrainVisualRenderer.sprite = Terrain.TerrainSprite;

        // Determinar el color según el estado de la casilla
        if (esBasePrincipal)
        {
            spriteRenderer.color = colorBasePrincipal;
        }
        else if (isSelected)
        {
            spriteRenderer.color = selectedColor;
        }
        else if (isHovered)
        {
            spriteRenderer.color = hoverColor;
        }
        else
        {
            spriteRenderer.color = Color.white;
        }
    }

    public void EnableBorder(bool enable)
    {
        outline.enabled = enable;
    }

    public void EnableAttackBorder(bool enable)
    {
        outlineAttack.enabled = enable;
    }

    public void SetTerrain(Terrain terrain)
    {
        if (terrain == null) return;

        Terrain = terrain;
        terrainType = terrain.Type;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        UpdateVisual();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.EditorUtility.SetDirty(spriteRenderer);
#endif
    }

    public void LoadTerrain(HexGridManager grid)
    {
        Terrain = grid.CreateTerrain(terrainType);
        UpdateVisual();
    }

    public void SetDestinoAgujeroDeGusano(HexCell c)
    {
        if (terrainType != HexTerrainType.TerrenoAgujeroDeGusano) return;

        destino = c;
    }

    ////////////////////////////////////////////////
    /// ESTRUCTURAS
    ///////////////////////////////////////////////
    public bool TrySetStructure(Structure structure)
    {
        if (structure == null) return false;

        //No permitimos tener 2 estructuras en la misma casilla
        if (occupyingStructure != null) return false;

        occupyingStructure = structure;
        return true;
    }

    public void ClearStructure()
    {
        if (occupyingStructure != null)
        {
            Destroy(occupyingStructure.gameObject);
            occupyingStructure = null;
        }
    }

    // Marcar visualmente la casilla como base principal
    public void MarcarComoBasePrincipal()
    {
        esBasePrincipal = true;
        UpdateVisual();
    }

    public void AddNeighborStructure(StructureTpe est)
    {
        if (!ComprobarEstructuraCercana(est))
        {
            listaEstructuras.Add(est);
        }
    }

    public bool ComprobarEstructuraCercana(StructureTpe est)
    {
        if (listaEstructuras.Contains(est)) return true;

        return false;
    }

    ////////////////////////////////////////////////
    /// MAPAS DE CALOR 
    ///////////////////////////////////////////////
    public void SetHeatmapColor(Color color)
    {
        if (heatmapOverlay == null) return;

        heatmapOverlay.color = color;
        heatmapOverlay.enabled = true;
    }

    public void HideHeatmap()
    {
        if (heatmapOverlay == null) return;

        heatmapOverlay.enabled = false;
    }
    public void ShowInfluenceNumber(float value) 
    {
        if (influenceNumber == null) return;
        {
            influenceNumber.gameObject.SetActive(true);
            if (float.IsPositiveInfinity(value)) influenceNumber.text = "∞";
            else if (float.IsNegativeInfinity(value)) influenceNumber.text = "-∞";
            else influenceNumber.text = value.ToString("0.##");
             
        }
    }
    public void HideInfluenceNumber()
    {
        if (influenceNumber != null)
            influenceNumber.gameObject.SetActive(false);
    }
}
