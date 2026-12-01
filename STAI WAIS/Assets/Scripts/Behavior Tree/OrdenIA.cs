// Datos que envia la IA global. No ejecutan acciones.
public enum EstrategiaIA { Recolectar, Expandirse, Defender, Atacar, Reagruparse }
public enum RolIA { ConquistarRecurso, Defender, CazarObjetivo, AtacarBase, Reagruparse, Retirada }

public class OrdenIA
{
    public RolIA Rol { get; private set; }
    public HexCoordinates Destino { get; private set; }
    public Troop Enemigo { get; private set; }
    public Structure Estructura { get; private set; }
    public BasePrincipal BaseObjetivo { get; private set; }

    public OrdenIA(RolIA rol, HexCoordinates destino, Troop enemigo = null,
        Structure estructura = null, BasePrincipal baseObjetivo = null)
    {
        Rol = rol;
        Destino = destino;
        Enemigo = enemigo;
        Estructura = estructura;
        BaseObjetivo = baseObjetivo;
    }
}
