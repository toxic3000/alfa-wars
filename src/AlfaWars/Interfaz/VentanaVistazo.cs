using System.Windows;
using System.Windows.Controls;
using AlfaWars.Api;
using AlfaWars.Datos;
using AlfaWars.Objetivos;
using AlfaWars.Personajes;

namespace AlfaWars.Interfaz;

/// <summary>
/// 3.0: «Tu cuenta en un vistazo» (Inicio): lo de la 2.1 a la 2.9 en cuatro cifras, cada una lleva a su sitio: tus puntos de maestría sin
/// gastar, la legendaria que tienes más cerca, lo que hay que revisar del equipo de tus personajes y el próximo metaevento que te sirve.
/// Lo que tarda (las rutas, tus personajes) se calcula aparte y se guarda: Inicio se repinta a menudo y no espera.
/// </summary>
public partial class VentanaAlfa
{
    /// <summary>Lo de tus personajes para el vistazo: piezas por revisar, cuántos personajes, cuántos de nivel 80 y el primero con algo que revisar.</summary>
    private static (string cuenta, DateTime cuando, Task<(int piezas, int personajes, int de80, string? primero)?> t)? _revisionVistazo;

    /// <summary>La tarea de las más cercanas a la que ya se le pidió repintar el vistazo al acabar (para no pedirlo en cada repintado).</summary>
    private static Task? _cercanasVigiladas;

    private void PintarVistazo()
    {
        InicioVistazo.Children.Clear();
        if (Estado.Cuenta is not { } c) { InicioVistazoTitulo.Visibility = Visibility.Collapsed; return; }
        var cifras = CifrasVistazo(c);
        InicioVistazoTitulo.Visibility = cifras.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var (cifra, accion, nombre) in cifras)
            InicioVistazo.Children.Add(Clic.Boton(cifra, () => IrAComando(accion), nombre));
    }

    private List<(Border cifra, string accion, string nombre)> CifrasVistazo(DatosCuenta c)
    {
        var r = new List<(Border, string, string)>();

        // 1. Maestrías (2.1): puntos sin gastar y para qué te llegan
        if (c.PermisosClave.Contains("progression") && c.Maestrias.Count > 0)
        {
            int sinGastar = c.Maestrias.Sum(m => Math.Max(0, m.Ganados - m.Gastados));
            // Revisión 3.0: «te llegan para» solo con puntos sin gastar y el resumen ya leído (antes, «aún no te llegan» sin saberlo)
            var plan = sinGastar > 0 && Maestrias.Ultimo(c.Cuenta) is { } res ? Maestrias.ParaElPlan(res) : null;
            string sub = sinGastar == 0 ? "consigue más con logros" : plan is { } p ? $"te llegan para «{p.siguiente.Pista.Nombre}»"
                : Maestrias.Ultimo(c.Cuenta) is null ? "mira para qué te llegan" : "aún no te llegan para un nivel";
            r.Add((Cifra("MAESTRÍAS", sinGastar == 0 ? "todo gastado" : $"{sinGastar} sin gastar", sub, "#8BE04E"), "cuenta:MAESTRÍAS", "Tus maestrías"));
        }

        // 2. La legendaria más cercana (2.2, 2.8): la primera de las más cercanas, como en la armería
        List<Armeria.Cercania>? masCerca = null;
        if (c.PermisosClave.Contains("inventories") && c.PermisosClave.Contains("unlocks") && Estado.Catalogo is not null
            && !c.Errores.Any(e => e.StartsWith("account/legendaryarmory")))   // revisión 3.0: sin tu armería, nada (antes, «calculando…» para siempre)
        {
            var piezasT = Fichas.PiezasLegendarias();
            var piezas = piezasT.IsCompletedSuccessfully ? piezasT.Result : null;
            bool lleno = piezas is { Count: > 0 } && Armeria.Candidatas(Armeria.Grupos(piezas, Armeria.Tuyas(c)), Armeria.Tuyas(c)).Count == 0;
            var cercanas = CercanasYa(c);
            if (cercanas is null && !lleno)
            {
                PrepararCercanas(c);
                // Cuando acaben las rutas, se repinta el vistazo (una vez por cálculo)
                if (_cercanas is { } cc && !cc.t.IsCompleted && !ReferenceEquals(_cercanasVigiladas, cc.t))
                {
                    _cercanasVigiladas = cc.t;
                    _ = cc.t.ContinueWith(_ => Dispatcher.BeginInvoke(() => { if (TabInicio.IsChecked == true) PintarVistazo(); }));
                }
            }
            _ = UsoDeTusPersonajes(c);   // revisión 3.0: lo mismo que usa la armería para elegir
            var uso = _usoPjs is { } u && u.cuenta == c.Cuenta && u.t.IsCompletedSuccessfully && u.t.Result is { } pjs ? pjs : null;
            masCerca = cercanas is { Count: > 0 } ? Armeria.MasCerca(cercanas, 4, uso is null ? null : UsoPorGrupo(cercanas, uso)) : null;
            var primera = masCerca?.FirstOrDefault();
            string valor, sub;
            if (lleno) { valor = "todo lleno"; sub = "tienes todos los huecos de la armería"; }
            else if (primera is not null) { valor = $"{primera.Porcentaje} %"; sub = primera.Pieza.Nombre; }
            else if (cercanas is not null) { valor = "—"; sub = "no se pudieron calcular las rutas"; }
            else if (piezasT.IsCompleted && piezas is null) { valor = "—"; sub = "sin la lista de legendarias (¿sin conexión?)"; }
            else { valor = "calculando…"; sub = "mirando las rutas"; }
            r.Add((Cifra("LEGENDARIA MÁS CERCA", valor, sub, "#E0B04B"), "cuenta:ARMERÍA LEGENDARIA", "Tu armería legendaria"));
        }

        // 3. El equipo de tus personajes (2.4): piezas por revisar
        if (c.PermisosClave.Contains("builds") && c.PermisosClave.Contains("characters"))
        {
            var t = RevisionParaVistazo(c);
            var v = t.IsCompletedSuccessfully ? t.Result : null;
            string valor = v is null ? (t.IsCompleted ? "—" : "leyendo…") : v.Value.de80 == 0 ? "—" : v.Value.piezas == 0 ? "todo en orden" : $"{v.Value.piezas} por revisar";
            string sub = v is null ? (t.IsCompleted ? "no se pudieron leer tus personajes" : "de tus personajes de nivel 80")
                : v.Value.de80 == 0 ? "aún no tienes personajes de nivel 80"
                : v.Value.piezas == 0 ? (v.Value.de80 == 1 ? "tu personaje de nivel 80" : $"tus {v.Value.de80} personajes de nivel 80")
                : $"en {Textos.N(v.Value.personajes, "personaje", "personajes")} de nivel 80";
            // Revisión 3.0: lleva al primer personaje con algo que revisar (antes, solo a la pestaña)
            r.Add((Cifra("EQUIPO", valor, sub, "#62A4DA"), v?.primero is { } pj ? "personaje:" + pj : "tab:Personajes", "Revisar el equipo de tus personajes"));
        }

        // 4. El próximo metaevento útil (2.9): para tus objetivos o, si no, para las legendarias que tienes más cerca
        if (Estado.Catalogo is not null)
        {
            var ahora = DateTime.UtcNow;
            var utiles = A.Objetivos.Where(o => !A.Conseguidos.Contains(o) && Estado.RutaEnCache(o)).Select(Estado.Ruta).OfType<NodoRuta>()
                .SelectMany(MetasDeMapa.DeRuta).Select(m => (m, para: "para tus objetivos")).ToList();
            // Revisión 3.0: de las que enseña la armería (antes, una cualquiera de la lista), con el nombre de la que lo necesita
            if (utiles.Count == 0 && masCerca is not null)
                utiles = masCerca.Where(x => x.Metas is { Count: > 0 })
                    .SelectMany(x => x.Metas!.Select(m => ((new NodoRuta { NombreAlt = m.objeto, Necesitas = m.faltan }, m.faltan, m.fase, m.mapa), "para " + x.Pieza.Nombre))).ToList();
            bool puesto = false;
            if (utiles.Count > 0)
            {
                var prox = Eventos.Calendario.Proximos(ahora, 25);
                var mejor = utiles.Select(u => (u.para, p: MetasDeMapa.Proximo(new[] { u.m }, ahora, TimeSpan.FromHours(24), prox, Eventos.Calendario.Hecho)))
                    .Where(x => x.p is not null).OrderBy(x => x.p!.Value.o.InicioUtc).FirstOrDefault();
                if (mejor.p is { } pm)
                {
                    var evento = Eventos.Calendario.Nombre(pm.o.Fase, A.NombresEnIngles);
                    r.Add((Cifra("METAEVENTO ÚTIL", MetasDeMapa.Cuando(pm.o, ahora).Replace("empieza en ", "en "), $"{evento} · {pm.nodo.Nombre} {mejor.para}", "#B57BFF"),
                        "evento:" + evento, "Ver el metaevento en Eventos"));
                    puesto = true;
                }
            }
            if (!puesto)
                r.Add((Cifra("METAEVENTO ÚTIL", "—", utiles.Count == 0 ? "lo que te falta no sale de un metaevento conocido" : "ninguno en las próximas 24 h", "#B57BFF"),
                    "tab:Eventos", "Ver los eventos"));
        }
        return r;
    }

    /// <summary>Cuántos personajes usarían el hueco de cada legendaria (para elegir la primera como en la armería).</summary>
    private static Dictionary<string, int> UsoPorGrupo(IEnumerable<Armeria.Cercania> cercanas, List<Armeria.UsoPersonaje> pjs)
    {
        var grupos = cercanas.Select(x => x.Pieza).GroupBy(p => p.Grupo)
            .Select(g => new GrupoArmeria(g.Key, Armeria.Nombre(g.Key).seccion, Armeria.Nombre(g.Key).nombre, 1, 0, g.ToList())).ToList();
        var uso = Armeria.Uso(grupos, pjs);
        // Como la armería: sin armas leídas, las armas sin cifra
        if (!pjs.Any(p => p.Armas.Count > 0)) foreach (var k in uso.Keys.Where(k => k.StartsWith("Weapon:")).ToList()) uso.Remove(k);
        return uso;
    }

    private Task<(int piezas, int personajes, int de80, string? primero)?> RevisionParaVistazo(DatosCuenta c)
    {
        // Revisión 3.0: un fallo también se guarda (2 minutos): antes se volvía a pedir en cada repintado, y el repintado lo pedía otra vez (bucle)
        if (_revisionVistazo is { } r && r.cuenta == c.Cuenta
            && (!r.t.IsCompleted || DateTime.UtcNow - r.cuando < (r.t.IsCompletedSuccessfully && r.t.Result is not null ? TimeSpan.FromMinutes(10) : TimeSpan.FromMinutes(2))))
            return r.t;
        var t = Leer();
        _revisionVistazo = (c.Cuenta, DateTime.UtcNow, t);
        // Cuando llegue, se repinta solo el vistazo (no todo Inicio), y solo si sigue siendo esta lectura
        _ = t.ContinueWith(_ => Dispatcher.BeginInvoke(() =>
        {
            if (TabInicio.IsChecked == true && _revisionVistazo is { } ya && ReferenceEquals(ya.t, t)) PintarVistazo();
        }));
        return t;

        static async Task<(int, int, int, string?)?> Leer()
        {
            try
            {
                var fichas = await Fichas.Leer();
                var obj = await Fichas.Detalles("items", fichas.SelectMany(f => f.Equipo.SelectMany(p => p.Mejoras.Concat(p.Infusiones).Append(p.Id))));
                var de80 = fichas.Where(f => f.Nivel >= 80 && f.Puesto.Any()).OrderByDescending(f => f.Horas).ToList();
                var avisos = de80.Select(f => (f, a: RevisionEquipo.Revisar(f.Puesto, obj))).ToList();
                return (avisos.Sum(x => RevisionEquipo.Piezas(x.a)), avisos.Count(x => x.a.Count > 0), de80.Count, avisos.FirstOrDefault(x => x.a.Count > 0).f?.Nombre);
            }
            catch (Exception ex) { Registro.Escribir("Vistazo (equipo): " + ex.Message); return null; }
        }
    }
}
