using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Linq;

public class Botones_tienda : MonoBehaviour
{
    [SerializeField] private GameObject ventana;
    [SerializeField] private GameObject boton;

    //public GameManager gameManager;

    [Header("Jugador y naves")]
    [SerializeField] private HumanPlayer player;
    public Troop[] troops;

    [Header("Grid manager")]
    [SerializeField] private HexGridManager gridManager;


    [Header("Textos")]
    [SerializeField] private TextMeshProUGUI textoNombre;

    [SerializeField] private TextMeshProUGUI textoDescripcion;

    [SerializeField] private TextMeshProUGUI textoCreditos;
    [SerializeField] private TextMeshProUGUI textoChatarra;
    [SerializeField] private TextMeshProUGUI textoTritio;
    [SerializeField] private TextMeshProUGUI textoCristal;

    [SerializeField] private TextMeshProUGUI textoAttack;
    [SerializeField] private TextMeshProUGUI textoHp;
    [SerializeField] private TextMeshProUGUI textoVelocity;

    [Header("Marcos de los botones")]
    [SerializeField] private GameObject[] marcosBotones;

    [Header("Cursores")]
    public Texture2D[] texturaCursor;

    private int tier = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        for(int i = 0; i < 7; i++) marcosBotones[i].SetActive(false);
        ActScreen();
    }

    public void OnClick(int n)
    {
        if (n == tier) return;
        marcosBotones[tier].SetActive(false);
        tier = n;
        ActScreen();
    }

    public void OpenWindow()
    {
        //Confirmamos que no se queda una navea seleccionada:
        player.selectedTroop = null;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        //Abrimos la tienda y ocultamos el botón:
        ventana.SetActive(true);
        boton.SetActive(false);

        //Desmarcamos las casillas marcadas por si hubo alguna nave seleccionada:
        DesmarcarCasillas();
        gridManager.DesmarcarVecinasBase();
    }

    public void CloseWindow()
    {
        boton.SetActive(true);
        ventana.SetActive(false);
    }

    public void Buy()
    {
        //Primero se comprueba si se puede comprar:
        if (player.creditos - troops[tier].creditos < 0 ||
            player.chatarra - troops[tier].chatarra < 0 ||
            player.tritio - troops[tier].tritio < 0 ||
            player.cristal - troops[tier].cristales < 0) return;

        //Actualizamos la nave seleccionada del jugador:
        player.selectedTroop = troops[tier];

        //Cosa para pintar zonas construibles
        foreach (Structure estructura in gridManager.estructuras) {
            if (player.selectedTroop.estructurasConstruibles.Contains(estructura.StructureType))
            {
                HexCell estrcuturaCell = estructura.GetComponentInParent<HexCell>();

                for (int i = 0; i < 6; i++) 
                {
                    HexCoordinates coordinates = estrcuturaCell.Coordinates.GetNeighbor(i);
                    if (gridManager.CoordinateInWorld(coordinates))
                    {
                        HexCell neighbourCell = gridManager.GetCell(coordinates);

                        if (!player.selectedTroop.impassableTerrains.Contains(neighbourCell.TerrainType))
                        {
                            neighbourCell.EnableBorder(true);
                        }
                    }
                }
            }
        }

        gridManager.MarcarVecinasBase();

        //Actualizamos el cursor:
        Texture2D textura = texturaCursor[tier];
        Vector2 centroCursor = new Vector2(textura.width / 2f, textura.height / 2f);
        Cursor.SetCursor(textura, centroCursor, CursorMode.Auto);
        
        //Cerramos la tienda:
        CloseWindow();
    }

    private void ActScreen()
    {
        Troop naveActual = troops[tier];

        if (player != null)
        {
            SkinFaction skin = naveActual.GetFactionSkin(player.faction);
            textoNombre.text = skin.factionTroopName;
            textoDescripcion.text = skin.factionDescription;
        }
        else
        {
            textoNombre.text = naveActual.name;
            textoDescripcion.text = naveActual.descripcion;
        }

        textoCreditos.text = naveActual.creditos.ToString();
        textoChatarra.text = naveActual.chatarra.ToString();
        textoTritio.text = naveActual.tritio.ToString();
        textoCristal.text = naveActual.cristales.ToString();

        textoAttack.text = naveActual.attack.ToString();
        textoHp.text = naveActual.hp.ToString();
        textoVelocity.text = naveActual.velocity.ToString();

        marcosBotones[tier].SetActive(true);
    }

    public void DesmarcarCasillas()
    {
        foreach (Structure estructura in gridManager.estructuras)
        {
            HexCell estrcuturaCell = estructura.GetComponentInParent<HexCell>();
            for (int i = 0; i < 6; i++) 
            {
                Debug.Log("3");
                HexCoordinates coordinates = estrcuturaCell.Coordinates.GetNeighbor(i);
                if (gridManager.CoordinateInWorld(coordinates))
                {
                    HexCell neighbourCell = gridManager.GetCell(coordinates);
                    neighbourCell.EnableBorder(false);
                }
            }
        }
    }
    
    // Update is called once per frame
    void Update()
    {
        
    }
}
