
using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class HexGridManager : MonoBehaviour //Administra todo el tablero
{
    public List<Structure> estructuras;//Lugar donde guardar todas las estructuras

    [Header("Configuracion del tablero")]
    public GameObject hexPrefab; //prefab del hexagono
    public int mapRadius = 6; //Radio del tablero N = 1 + 3R(R+1) donde N = numero de casillas y R el radio
    public float hexSize = 1f; //tamaño del hexagono y separacion entre los centros

    private Dictionary<HexCoordinates, HexCell> cells = new Dictionary<HexCoordinates, HexCell>(); //almacena las casillas
    private HexCell selectedCell;

    //private HexCoordinates destinoAgujero;
    private HexCell agujeroDeGusano1;
    private HexCell agujeroDeGusano2;

    [Header("Prefabs de estructuras")]
    [SerializeField] private Structure macronavePrefab;
    [SerializeField] private Structure planetaPrefab;
    [SerializeField] private Structure asteroidesPrefab;
    [SerializeField] private Structure kyberPrefab;

    [Header("Naves principales")]
    [SerializeField] private BasePrincipal navePrincipalHumanoPrefab;
    [SerializeField] private BasePrincipal navePrincipalIAPrefab;

    [Header("Bases de los jugadores")]          //Estas bases para que los jugadores tengan instanciadas sus bases ya al empezar - More
    [SerializeField] private HumanPlayer humanPlayer;
    [SerializeField] private AIPlayer aiPlayer;

    [Header("Configuración de generación")]
    [SerializeField] private int minStructuresPerType = 2; //salvo el Kyber, el resto de estructuras se generan de 1 a 3 estructuras
    [SerializeField] private int maxStructuresPerType = 3;

    // Probabilidad relativa de aparecer en su terreno favorito
    [SerializeField] private int preferredTerrainWeight = 5; //He hecho que todas las estructuras aparezcan en todos los terrenos pero que tengan tendencia a aparecer en el "suyo"
    // Probabilidad relativa de aparecer en otros terrenos
    [SerializeField] private int otherTerrainWeight = 1;

    [Header("Sprites de terrenos")]
    [SerializeField] private Sprite espacioSprite;
    [SerializeField] private Sprite orbitaSprite;
    [SerializeField] private Sprite asteroidesSprite;
    [SerializeField] private Sprite escombrosSprite;
    [SerializeField] private Sprite nebulosaSprite;
    [SerializeField] private Sprite agujeroGusanoSprite;

    private List<HexCell> vecinasDeBase = new List<HexCell>{};

    private void Start()
    {
        RegistrarGrid();

        bool primerAgujeroConectado = false;

        foreach (HexCell cell in cells.Values)
        {
            cell.Initialize(this, cell.Coordinates);
            cell.LoadTerrain(this);

            if (cell.Terrain == null)
            {
                Debug.LogError(
                    "No se pudo cargar el terreno de: " + cell.Coordinates
                );
            }

            else if (cell.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano)
            {
                Debug.Log("Conectando");
                if (agujeroDeGusano1 == null) //NO hay otro agujero de gusano encontrado aún:
                {
                    //destinoAgujero = cell.Coordinates;
                    agujeroDeGusano1 = cell;
                    Debug.Log("Conectando1");
                }

                else if (agujeroDeGusano2 == null) //NO hay otro agujero de gusano encontrado aún:
                {
                    //destinoAgujero = cell.Coordinates;
                    agujeroDeGusano2 = cell;
                    Debug.Log("Conectando2");
                }

                if(agujeroDeGusano1 != null && agujeroDeGusano2 != null) //Ya se ha encontrado el otro agujero de gusano:
                {
                    if (!primerAgujeroConectado)
                    {
                        //Creamos las coorrelaciones:
                        cell.SetDestinoAgujeroDeGusano(agujeroDeGusano1);
                        agujeroDeGusano1.SetDestinoAgujeroDeGusano(cell);
                    }
                    else
                    {
                        //Creamos las coorrelaciones:
                        cell.SetDestinoAgujeroDeGusano(agujeroDeGusano2);
                        agujeroDeGusano2.SetDestinoAgujeroDeGusano(cell);
                    }
                    Debug.Log("Conexióon");
                }
            }
        }

        // Generamos las naves principales antes de las estructuras.
        GenerarNavesPrincipales();

        GenerarEstructuras();

        Debug.Log("Casillas registradas: " + cells.Count);
    }

    private void RegistrarGrid()
    {
        cells.Clear();

        HexCell[] existingCells = GetComponentsInChildren<HexCell>();

        foreach (HexCell cell in existingCells)
        {
            if (!cells.ContainsKey(cell.Coordinates))
                cells.Add(cell.Coordinates, cell);
        }
    }

    //Generar el tablero
    public void GenerateGrid()
    {
        Debug.Log("Generando tablero...");

        for (int q = -mapRadius; q <= mapRadius; q++) //recorrer coordenada Q. Reccore desde -mapRadius hasta +mapRadius -> Ej: -5,-4,-3...3,4,5
        {
            //Calcular los límites de R para crear tablero hexagonal en lugar de cuadrado
            int MinRadius = Mathf.Max(-mapRadius, -q - mapRadius);
            int MaxRadius = Mathf.Min(mapRadius, -q + mapRadius);

            for (int r = MinRadius; r <= MaxRadius; r++)
            {
                HexCoordinates coordinates = new HexCoordinates(q, r);
                Vector3 position = AxialToWorld(coordinates); //convertir las coordenadas a posicion de Unity

                //Crear una copia del prefab
                GameObject hexObject = Instantiate(hexPrefab, position, Quaternion.identity, transform);

                //Busca el componente HexCell dentro del objeto que acabamos de crear.
                //Así podemos acceder a sus métodos y variables.
                HexCell cell = hexObject.GetComponent<HexCell>();

                cell.Initialize(this, coordinates);

                Terrain terrain = GenerateTerrain();
                cell.SetTerrain(terrain);

                cells.Add(coordinates, cell); //Añadimos al diccionario
            }
        }
    }

    public Vector3 AxialToWorld(HexCoordinates hex) //convierte coordenadas axiales a coordenadas de Unity
    {
        float x = hexSize * Mathf.Sqrt(3f) * (hex.Q + hex.R / 2f);
        float y = hexSize * 1.5f * hex.R;

        return transform.position + new Vector3(x, y, 0);
    }

    public HexCell GetCell(HexCoordinates coordinates)
    {
        cells.TryGetValue(coordinates, out HexCell cell);
        return cell;
    }

    public bool CoordinateInWorld(HexCoordinates coordinates)
    {
        cells.TryGetValue(coordinates, out HexCell cell);
        return cell is not null;
    }

    public void SelectCell(HexCell cell)
    {
        //Quitar la seleccion anterior
        if (selectedCell != null) { selectedCell.SetSelected(false); }

        //Guardar la nueva seleccion
        selectedCell = cell;

        //activar visualmente la nueva seleccion
        selectedCell.SetSelected(true);

        Debug.Log("Casilla seleccionada: " + cell.Coordinates);
    }

    public void DesSelectCell()
    {
        selectedCell.SetSelected(false);
        selectedCell = null;
    }

    //////////////////////////////////////////////////////////////
    /////////////////CREACION DE TERRENOS/////////////////////////
    //////////////////////////////////////////////////////////////

    public Terrain CreateTerrain(HexTerrainType type) //
    {
        switch (type) //se crean los terrenos con los valores: Typo de terreno, Coste de movimiento, Bono de Defensa, Color del terreno
        {
            case HexTerrainType.TerrenoEspacio:
                return new Terrain(type, 1, 0,
                    Color.white, espacioSprite);

            case HexTerrainType.TerrenoOrbitaPlanetaria:
                return new Terrain(type, 2, 0,
                    Color.white, orbitaSprite);

            case HexTerrainType.TerrenoAsteroides:
                return new Terrain(type, 3, 1,
                    Color.white, asteroidesSprite);

            case HexTerrainType.TerrenoEscombros:
                return new Terrain(type, 5, 3,
                    Color.white, escombrosSprite);

            case HexTerrainType.TerrenoNebulosa:
                return new Terrain(type, 3, -1,
                    Color.white, nebulosaSprite);

            case HexTerrainType.TerrenoAgujeroDeGusano:
                return new Terrain(type, 0, 0,
                    Color.white, agujeroGusanoSprite);

            default:
                return null;
        }
    }

    private Terrain GenerateTerrain() //Generador aleatorio de terrenos. Por ahora los terrenos se generan aleatoriamente. Con (más o menos), la misma probabilidad de que se generen. Cuando el mapa esté diseñado lo cambiaré.
    {
        float random = Random.Range(0f, 100f);

        if (random < 16f)
            return CreateTerrain(HexTerrainType.TerrenoEspacio);

        if (random < 32f)
            return CreateTerrain(HexTerrainType.TerrenoOrbitaPlanetaria);

        if (random < 48f)
            return CreateTerrain(HexTerrainType.TerrenoAsteroides);

        if (random < 64f)
            return CreateTerrain(HexTerrainType.TerrenoEscombros);

        if (random < 80)
            return CreateTerrain(HexTerrainType.TerrenoNebulosa);

        return CreateTerrain(HexTerrainType.TerrenoEspacio);
    }

    //Forma de obtener el tipo de terreno
    public Terrain GetTerrain(HexCoordinates coordinates)
    {
        HexCell hex = GetCell(coordinates);

        //return hex.Terrain;
        return hex != null ? hex.Terrain : null;
    }

    //////////////////////////////////////////////////////////////
    /////////////////CREACION DE ESTRUCTURAS//////////////////////
    //////////////////////////////////////////////////////////////

    private void GenerarEstructuras()
    {
        // Evitamos duplicar estructuras si se vuelve a ejecutar
        LimpiarEstructuras();

        // El centro del tablero, en coordenadas axiales, es (0,0)
        HexCoordinates centro = new HexCoordinates(0, 0);
        HexCell celdaCentro = GetCell(centro);

        if (celdaCentro == null)
            Debug.Log("No se ha encontrado la casilla central");
        else
        {
            CrearEstructuraEnCelda(celdaCentro, kyberPrefab);
        }

        GenerarEstructurasAleatorias(macronavePrefab, HexTerrainType.TerrenoEscombros);
        GenerarEstructurasAleatorias(planetaPrefab, HexTerrainType.TerrenoOrbitaPlanetaria);
        GenerarEstructurasAleatorias(asteroidesPrefab, HexTerrainType.TerrenoAsteroides);

        Debug.Log("Generación de estructuras completada.");
    }

    private void GenerarEstructurasAleatorias(Structure prefab, HexTerrainType terrenoPreferido)
    {
        if (prefab == null) return;

        int cantidad = Random.Range(minStructuresPerType, maxStructuresPerType + 1);//Cantidad aleatoria de 1 a 3

        //casillas disponibles
        List<HexCell> celdasDisponibles = new List<HexCell>();

        foreach (HexCell cell in cells.Values)
        {
            // Reservamos las casillas de las bases principales.
            if (cell.Coordinates.Q == -mapRadius && cell.Coordinates.R == 0) continue;
            if (cell.Coordinates.Q == mapRadius && cell.Coordinates.R == 0) continue;

            // No permitimos colocar las estructuras aleatorias en el centro,porque el centro está reservado para el Kyber.
            if (cell.Coordinates.Q == 0 && cell.Coordinates.R == 0) continue;

            // No colocamos estructuras en casillas que ya tienen otra
            if (cell.HasStructure) continue;

            // No colocamos estructuras en casillas ocupadas por unidades o bases principales
            if (cell.IsOccupied) continue;

            //No ponemos estructuras en aujeros de gusano
            if (cell.TerrainType == HexTerrainType.TerrenoAgujeroDeGusano) continue;

            celdasDisponibles.Add(cell);
        }

        //Si hay menos casillas disponibles que estructuras solicitadas, reducimos la cantidad para evitar errores.
        cantidad = Mathf.Min(cantidad, celdasDisponibles.Count);

        for (int i = 0; i < cantidad; i++)
        {
            HexCell celdaElegida = ElegirCeldaPonderada(celdasDisponibles, terrenoPreferido);

            if (celdaElegida == null) break;

            CrearEstructuraEnCelda(celdaElegida, prefab);

            //Evitamos repetir la casilla elegida
            celdasDisponibles.Remove(celdaElegida);
        }
    }

    private HexCell ElegirCeldaPonderada(List<HexCell> celdasDisponibles, HexTerrainType terrenoPreferido)
    {
        if (celdasDisponibles == null || celdasDisponibles.Count == 0) return null;

        int pesoTotal = 0;

        //Calculamos el peso total de todas las casillas
        foreach (HexCell cell in celdasDisponibles)
        {
            if (cell.TerrainType == terrenoPreferido)
                pesoTotal += preferredTerrainWeight;
            else
                pesoTotal += otherTerrainWeight;
        }

        if (pesoTotal <= 0)
            return celdasDisponibles[Random.Range(0, celdasDisponibles.Count)];

        //Elegimos un número aleatorio dentro del peso total
        int numeroAleatorio = Random.Range(0, pesoTotal);

        //Recorremos las casillas hasta encontrar la seleccionada
        foreach (HexCell cell in celdasDisponibles)
        {
            int peso;

            if (cell.TerrainType == terrenoPreferido) peso = preferredTerrainWeight;
            else peso = otherTerrainWeight;

            numeroAleatorio -= peso;

            if (numeroAleatorio < 0) return cell;
        }

        // Caso de seguridad
        return celdasDisponibles[celdasDisponibles.Count - 1];
    }

    private Structure CrearEstructuraEnCelda(HexCell cell, Structure prefab)  // esto era void ahora es Structure
    {
        if (cell == null || prefab == null) return null;
        if (cell.HasStructure) return null;

        Structure nuevaEstructura = Instantiate(prefab, cell.transform.position, Quaternion.identity, cell.transform);
        nuevaEstructura.transform.localPosition = Vector3.zero;

        if (!cell.TrySetStructure(nuevaEstructura))
        {
            Destroy(nuevaEstructura.gameObject);
            return null;
        }

        Debug.Log(
            "Estructura " + nuevaEstructura.StructureType +
            " creada en " + cell.Coordinates +
            " sobre el terreno " + cell.TerrainType
        );

        // Damos a conocer a las casillas colindantes de la estructura:
        for (int i = 0; i < 6; i++)
        {
            HexCoordinates coordenadas = cell.Coordinates.GetNeighbor(i);

            if (CoordinateInWorld(coordenadas))
            {
                HexCell casilla = GetCell(coordenadas);
                casilla.AddNeighborStructure(nuevaEstructura.StructureType);
            }
        }

        estructuras.Add(nuevaEstructura);

        return nuevaEstructura;
    }

    // Generación de las bases principales en los extremos del tablero
    private void GenerarNavesPrincipales()
    {
        // Posiciones dinámicas según el radio del tablero.
        HexCoordinates coordenadasHumano =
            new HexCoordinates(-mapRadius, 0);

        HexCoordinates coordenadasIA =
            new HexCoordinates(mapRadius, 0);

        HexCell celdaHumano = GetCell(coordenadasHumano);
        HexCell celdaIA = GetCell(coordenadasIA);

        // Crear base del jugador humano.
        if (celdaHumano != null && navePrincipalHumanoPrefab != null)
        {
            BasePrincipal baseHumana = Instantiate(
                navePrincipalHumanoPrefab,
                celdaHumano.transform.position,
                Quaternion.identity
            );

            baseHumana.Inicializar(celdaHumano, humanPlayer);

            celdaHumano.MarcarComoBasePrincipal();
        }
        else
        {
            Debug.LogError("No se pudo crear la base principal humana.");
        }

        //Damos a conocer a las casillas alrededor de que hay una base:
        for (int i = 0; i < 6; i++)
        {
            HexCoordinates coordinates = celdaHumano.Coordinates.GetNeighbor(i);
            if (CoordinateInWorld(coordinates))
            {
                HexCell neighbourCell = GetCell(coordinates);
                vecinasDeBase.Add(neighbourCell);
                neighbourCell.tieneBaseCerca = true;
            }
        }

        // Crear base de la IA.
        if (celdaIA != null && navePrincipalIAPrefab != null)
        {
            BasePrincipal baseIA = Instantiate(
                navePrincipalIAPrefab,
                celdaIA.transform.position,
                Quaternion.identity
            );

            baseIA.Inicializar(celdaIA, aiPlayer);

            celdaIA.MarcarComoBasePrincipal();
        }
        else
        {
            Debug.LogError("No se pudo crear la base principal de la IA.");
        }
    }

    private void LimpiarEstructuras()
    {
        foreach (HexCell cell in cells.Values)
        {
            if (cell.HasStructure) cell.ClearStructure();
        }
    }

    public void MarcarVecinasBase()
    {
        foreach(HexCell celda in vecinasDeBase) celda.EnableBorder(true);
    }

    public void DesmarcarVecinasBase()
    {
        foreach(HexCell celda in vecinasDeBase) celda.EnableBorder(false);
    }

#if UNITY_EDITOR
    [ContextMenu("Generar tablero en escena")]
    private void GenerateGridInEdtor()
    {
        // Comprobar que el HexGridManager pertenece a la escena
        if (UnityEditor.EditorUtility.IsPersistent(this))
        {
            Debug.LogError(
                "No se puede generar el tablero desde un prefab del Project. " +
                "Selecciona el HexGridManager de la Hierarchy."
            );

            return;
        }

        // Eliminar el tablero anterior
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        cells.Clear();
        selectedCell = null;

        // Generar el tablero
        GenerateGrid();

        Debug.Log("Tablero generado correctamente en la escena.");
    }
#endif
}
