using AlfaWars.Datos;

namespace AlfaWars.Pruebas;

/// <summary>Pruebas de la 1.5: filtros escritos en la búsqueda y lo tuyo primero.</summary>
public class PruebasVersion150
{
    [Fact]
    public void Entiende_los_filtros_escritos_en_cualquier_orden()
    {
        var f = FiltrosBusqueda.Separar("r:exo espada t:arma #tengo n:80");
        Assert.Equal("espada", f.Texto);
        Assert.Equal("Exotic", f.Rareza);
        Assert.Equal("Arma", f.Tipo);
        Assert.Equal(80, f.NivelMin);
        Assert.Equal(80, f.NivelMax);
        Assert.True(f.Tengo);
        Assert.False(f.Fabricar);
        Assert.True(f.Alguno);
        Assert.Empty(f.NoEntendidos);
    }

    [Fact]
    public void Sin_tildes_con_prefijos_y_rangos_de_nivel()
    {
        Assert.Equal("Legendary", FiltrosBusqueda.Separar("r:LEG").Rareza);
        Assert.Equal("Exotic", FiltrosBusqueda.Separar("rareza:exótico").Rareza);
        Assert.Equal("Material", FiltrosBusqueda.Separar("t:mat").Tipo);
        var n = FiltrosBusqueda.Separar("n:>=60");
        Assert.Equal(60, n.NivelMin); Assert.Null(n.NivelMax);
        var r = FiltrosBusqueda.Separar("n:70-80");
        Assert.Equal((70, 80), (r.NivelMin!.Value, r.NivelMax!.Value));
        Assert.Equal(79, FiltrosBusqueda.Separar("n:<80").NivelMax);
        var marcas = FiltrosBusqueda.Separar("#fab #fav #bazar");
        Assert.True(marcas.Fabricar && marcas.Favoritos && marcas.Bazar);
        Assert.Equal((60, 80), (FiltrosBusqueda.Separar("n:80-60").NivelMin!.Value, FiltrosBusqueda.Separar("n:80-60").NivelMax!.Value));   // al revés también
        Assert.Equal(int.MaxValue, FiltrosBusqueda.Separar("n:>2147483647").NivelMin);                                                     // sin desbordar
        Assert.Contains("t:.", FiltrosBusqueda.Separar("t:.").NoEntendidos);                                                                // antes valía «Armadura»
    }

    [Fact]
    public void Lo_que_no_entiende_lo_dice_y_lo_normal_se_busca()
    {
        var f = FiltrosBusqueda.Separar("r:xyz #nada moneda mística");
        Assert.Equal("moneda mística", f.Texto);
        Assert.Equal(new[] { "r:xyz", "#nada" }, f.NoEntendidos);
        Assert.False(f.Alguno);
        Assert.Equal("Ecto: 1", FiltrosBusqueda.Separar("Ecto: 1").Texto);   // «clave:» que no es un filtro se busca tal cual
    }

    [Fact]
    public void A_igualdad_de_coincidencia_va_antes_lo_tuyo()
    {
        var cat = new Catalogo { Objetos = new()
        {
            new Objeto(1, "Espada de prueba", "Weapon", "Exotic", 80, "", false),
            new Objeto(2, "Espada de prueba", "Weapon", "Rare", 80, "", false),
        } };
        var b = new Buscador(cat);
        Assert.Equal(1, b.Buscar("espada").resultados[0].Objeto.Id);                              // por rareza
        Assert.Equal(2, b.Buscar("espada", preferido: o => o.Id == 2).resultados[0].Objeto.Id);   // pero lo tuyo antes
        Assert.Equal(1, b.Buscar("espada").resultados[0].Objeto.Id);                              // y no se queda para la siguiente
    }
}
