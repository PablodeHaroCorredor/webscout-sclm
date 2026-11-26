using System.Globalization;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using WebScout.Web.Features.Identity.Domain;

namespace WebScout.Web.Features.Participants.ImportarAsde;

internal static partial class LectorAsde
{
    public const long MaxBytes = 5 * 1024 * 1024;
    private const int MaxFilas = 20_000;
    private const string ReferenciaPersona = "stic_contacts_relationships_contactscontacts_ida";
    private const string NumeroNacional = "Nº de socio Scouts de España";
    private const string NumeroDocumento = "Número de documento de identidad";
    private const string TipoDocumento = "Tipo de documento de identidad";

    private static readonly Dictionary<string, RamaScout> Ramas = new(StringComparer.Ordinal)
    {
        ["castores"] = RamaScout.Castores, ["lobatos"] = RamaScout.Manada, ["manada"] = RamaScout.Manada,
        ["scouts"] = RamaScout.Tropa, ["tropa"] = RamaScout.Tropa, ["escultas"] = RamaScout.Escultas,
        ["rovers"] = RamaScout.Clan, ["clan"] = RamaScout.Clan
    };

    public static LoteAsde Leer(byte[] membresias, byte[] personas)
    {
        var incidencias = new List<IncidenciaAsde>();
        var tablaPersonas = LeerTabla(personas, "Personas", ["ID", "Nombre", "Apellidos", NumeroNacional],
            ["Fecha de nacimiento", NumeroDocumento, TipoDocumento, .. ColumnasTutor(1), .. ColumnasTutor(2)], incidencias);
        var tablaMembresias = LeerTabla(membresias, "Membresías", ["ID", ReferenciaPersona, "Activo", "Sección", "Fecha de alta"],
            ["Eliminado", "Estado", "Fecha de baja"], incidencias);

        var porPersona = AgruparIds(tablaPersonas, "ID", incidencias, "El ID de persona falta o no es válido.");
        var porMembresia = AgruparIds(tablaMembresias, "ID", incidencias, "El ID de membresía falta o no es válido.");
        var activas = new List<(FilaCsv Fila, Guid Persona)>();
        var inactivas = 0;
        foreach (var fila in tablaMembresias.Filas)
        {
            if (!TryActivo(fila["Activo"], out var activo))
            {
                incidencias.Add(new("Membresías", fila.Linea, "El valor de Activo debe indicar sí o no."));
                continue;
            }

            if (fila["Eliminado"] is { Length: > 0 } eliminado)
            {
                if (!TryActivo(eliminado, out var borrado))
                {
                    incidencias.Add(new("Membresías", fila.Linea, "El campo Eliminado contiene un valor desconocido."));
                    continue;
                }
                activo &= !borrado;
            }

            if (!activo)
            {
                inactivas++;
                continue;
            }

            if (!Guid.TryParse(fila[ReferenciaPersona], out var persona) || persona == Guid.Empty)
            {
                incidencias.Add(new("Membresías", fila.Linea, "Falta un identificador de persona válido."));
                continue;
            }
            activas.Add((fila, persona));
        }

        var personasActivas = activas.Select(x => x.Persona).ToHashSet();
        var repetidas = activas.GroupBy(x => x.Persona).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var filas = new List<FilaAsde>();
        foreach (var (fila, persona) in activas)
        {
            if (!Guid.TryParse(fila["ID"], out var id) || !porMembresia.TryGetValue(id, out var candidatas) ||
                candidatas.Count != 1 || repetidas.Contains(persona))
            {
                incidencias.Add(new("Membresías", fila.Linea, "La membresía o la referencia de persona está repetida o es inválida."));
                continue;
            }
            if (!porPersona.TryGetValue(persona, out var coincidencias) || coincidencias.Count != 1)
            {
                incidencias.Add(new("Membresías", fila.Linea, "La persona enlazada falta en Personas o su ID está duplicado."));
                continue;
            }

            var estado = Normalizar(fila["Estado"]);
            if (fila["Fecha de baja"].Length != 0 || estado is "inactivo" or "inactiva" or "baja")
            {
                incidencias.Add(new("Membresías", fila.Linea, "La fila activa contiene una baja o un estado contradictorio."));
                continue;
            }
            var seccion = Normalizar(fila["Sección"]);
            var adulto = seccion is "scouter" or "scouters";
            if (!Ramas.TryGetValue(seccion, out var rama) && !adulto)
            {
                incidencias.Add(new("Membresías", fila.Linea, "La sección no coincide con una rama de ASDE ni con Scouters."));
                continue;
            }
            if (!Fecha(fila["Fecha de alta"], out var alta) || alta > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                incidencias.Add(new("Membresías", fila.Linea, "La fecha de alta es inválida o futura."));
                continue;
            }
            var ficha = coincidencias[0];
            DateOnly? nacimiento = null;
            if (!adulto)
            {
                if (!Fecha(ficha["Fecha de nacimiento"], out var fecha) || fecha > alta)
                {
                    incidencias.Add(new("Personas", ficha.Linea, "La fecha de nacimiento falta o es posterior al alta."));
                    continue;
                }
                nacimiento = fecha;
            }

            if (ficha["Nombre"].Length is 0 or > 100 || ficha["Apellidos"].Length is 0 or > 150 ||
                (adulto && ficha["Nombre"].Length + ficha["Apellidos"].Length + 1 > 150))
            {
                incidencias.Add(new("Personas", ficha.Linea, "El nombre o los apellidos faltan o son demasiado largos."));
                continue;
            }
            var numero = ficha[NumeroNacional];
            if (numero.Length is 0 or > 50 || !numero.All(char.IsAsciiDigit) || numero.All(c => c == '0'))
            {
                incidencias.Add(new("Personas", ficha.Linea, "El número nacional de socio falta o es inválido."));
                continue;
            }

            IReadOnlyList<TutorDeclaradoAsde> tutores = adulto ? [] :
                new[] { LeerTutor(ficha, 1, incidencias), LeerTutor(ficha, 2, incidencias) }.OfType<TutorDeclaradoAsde>().ToArray();
            filas.Add(new(fila.Linea, persona, id, numero, ficha["Nombre"], ficha["Apellidos"], alta, nacimiento,
                adulto ? null : rama, adulto ? null : LeerDni(ficha, incidencias), tutores));
        }
        var numerosRepetidos = filas.GroupBy(f => f.Numero, StringComparer.Ordinal).Where(g => g.Count() > 1)
            .Select(g => g.Key).ToHashSet();
        foreach (var fila in filas.Where(f => numerosRepetidos.Contains(f.Numero)))
        {
            incidencias.Add(new("Membresías", fila.Fila, "El número nacional se repite entre las membresías activas del lote."));
        }

        return new(Convert.ToHexString(SHA256.HashData(membresias)), Convert.ToHexString(SHA256.HashData(personas)),
            filas.Where(f => !numerosRepetidos.Contains(f.Numero)).ToArray(), incidencias, personasActivas, inactivas,
            porPersona.Keys.Count(id => !personasActivas.Contains(id)));
    }

    private static string? LeerDni(FilaCsv ficha, List<IncidenciaAsde> incidencias)
    {
        var numero = ficha[NumeroDocumento];
        if (numero.Length == 0) return null;

        if (Normalizar(ficha[TipoDocumento]) is "dni" or "nie" or "nif" &&
            numero.Length <= 20 && numero.Any(char.IsAsciiDigit) &&
            numero.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '.'))
        {
            return NormalizarDni(numero);
        }

        incidencias.Add(new("Personas", ficha.Linea,
            "Revise el tipo o el formato del documento de identidad. El resto de la ficha se puede importar."));
        return null;
    }

    internal static string NormalizarDni(string numero) =>
        numero.Replace(" ", "").Replace("-", "").Replace(".", "").ToUpperInvariant();

    private static IEnumerable<string> ColumnasTutor(int i)
    {
        var prefijo = $"Tutor {i}. ";
        return new[] { "Nombre", "Apellidos", "Correo electrónico", "Móvil", "Teléfono casa", "Teléfono trabajo" }
            .Select(campo => prefijo + campo);
    }

    private static TutorDeclaradoAsde? LeerTutor(FilaCsv fila, int i, List<IncidenciaAsde> incidencias)
    {
        var prefijo = $"Tutor {i}. ";
        var nombre = $"{fila[prefijo + "Nombre"]} {fila[prefijo + "Apellidos"]}".Trim();
        var correo = fila[prefijo + "Correo electrónico"];
        if (correo.Length != 0 && (correo.Length > 254 || !MailAddress.TryCreate(correo, out var mail) ||
            !string.Equals(mail.Address, correo, StringComparison.OrdinalIgnoreCase)))
        {
            incidencias.Add(new("Personas", fila.Linea, $"El correo del tutor {i} es inválido. El resto de la ficha se puede importar."));
            correo = "";
        }
        var telefonos = new[] { fila[prefijo + "Móvil"], fila[prefijo + "Teléfono casa"], fila[prefijo + "Teléfono trabajo"] };
        var telefono = telefonos.FirstOrDefault(t => t.Length is > 0 and <= 40 && t.Count(char.IsAsciiDigit) >= 7 && FormatoTelefono().IsMatch(t));
        if (telefono is null && telefonos.Any(t => t.Length > 0))
        {
            incidencias.Add(new("Personas", fila.Linea, $"El teléfono del tutor {i} es inválido. El resto de la ficha se puede importar."));
        }
        if (nombre.Length > 250)
        {
            incidencias.Add(new("Personas", fila.Linea, $"El nombre del tutor {i} es demasiado largo. El resto de la ficha se puede importar."));
            nombre = "";
        }
        return nombre.Length == 0 && correo.Length == 0 && telefono is null
            ? null : new(i, VacíoANulo(nombre), VacíoANulo(correo), telefono);
    }

    private static string? VacíoANulo(string valor) => valor.Length == 0 ? null : valor;
    private static bool Fecha(string valor, out DateOnly fecha) =>
        DateOnly.TryParseExact(valor, ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);

    private static bool TryActivo(string valor, out bool activo)
    {
        var normalizado = Normalizar(valor);
        activo = normalizado is "1" or "si" or "yes" or "true" or "activo" or "activa";
        return activo || normalizado is "0" or "no" or "false" or "inactivo" or "inactiva";
    }

    internal static string Normalizar(string valor)
    {
        var sinTildes = new string(valor.Trim().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return Espacios().Replace(sinTildes.ToLowerInvariant(), " ");
    }

    private static Dictionary<Guid, List<FilaCsv>> AgruparIds(TablaCsv tabla, string columna,
        List<IncidenciaAsde> incidencias, string error)
    {
        var claves = new Dictionary<Guid, List<FilaCsv>>();
        foreach (var fila in tabla.Filas)
        {
            if (!Guid.TryParse(fila[columna], out var id) || id == Guid.Empty)
            {
                incidencias.Add(new(tabla.Archivo, fila.Linea, error));
                continue;
            }
            if (!claves.TryGetValue(id, out var grupo))
            {
                grupo = [];
                claves.Add(id, grupo);
            }
            grupo.Add(fila);
        }
        return claves;
    }

    private static TablaCsv LeerTabla(byte[] bytes, string archivo, string[] obligatorias, string[] opcionales,
        List<IncidenciaAsde> incidencias)
    {
        if (bytes.LongLength is 0 or > MaxBytes)
        {
            throw new ArgumentException($"{archivo} debe ser un CSV de hasta 5 MB.");
        }
        string texto;
        try
        {
            texto = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            texto = CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(bytes);
        }
        texto = texto.TrimStart('\uFEFF');
        if (texto.Contains('\0'))
        {
            throw new ArgumentException($"{archivo} debe estar codificado en UTF-8 o Windows-1252.");
        }
        using var lector = new StringReader(texto);
        var primeraLinea = lector.ReadLine() ?? "";
        var tieneDirectivaSeparador = primeraLinea.ToLowerInvariant() is "sep=;" or "sep=,";
        char separador;
        if (tieneDirectivaSeparador)
        {
            separador = primeraLinea[4];
        }
        else
        {
            separador = primeraLinea.Count(c => c == ';') > primeraLinea.Count(c => c == ',') ? ';' : ',';
        }
        using var csv = new TextFieldParser(new StringReader(tieneDirectivaSeparador ? lector.ReadToEnd() : texto));
        csv.SetDelimiters(separador.ToString());
        csv.HasFieldsEnclosedInQuotes = true;
        string[] cabecera;
        try { cabecera = csv.ReadFields() ?? []; }
        catch (MalformedLineException) { throw new ArgumentException($"La cabecera de {archivo} no es un CSV válido."); }

        var indices = new Dictionary<string, int>(StringComparer.Ordinal);
        var normalizadas = cabecera.Select(Normalizar).ToArray();
        foreach (var columna in obligatorias.Concat(opcionales))
        {
            var posiciones = Enumerable.Range(0, cabecera.Length).Where(i => normalizadas[i] == Normalizar(columna)).ToArray();
            if (posiciones.Length > 1 || (posiciones.Length == 0 && obligatorias.Contains(columna)))
            {
                throw new ArgumentException($"En {archivo}, la columna «{columna}» falta o está repetida.");
            }
            if (posiciones.Length == 1) indices.Add(columna, posiciones[0]);
        }
        var filas = new List<FilaCsv>();
        for (var leidas = 0; !csv.EndOfData; leidas++)
        {
            if (leidas >= MaxFilas) throw new ArgumentException($"{archivo} supera el límite de {MaxFilas} registros.");
            var linea = csv.LineNumber + (tieneDirectivaSeparador ? 1 : 0);
            string[]? valores;
            try { valores = csv.ReadFields(); }
            catch (MalformedLineException) { incidencias.Add(new(archivo, linea, "La fila contiene comillas CSV inválidas.")); continue; }
            if (valores is null || valores.Length != cabecera.Length)
            {
                incidencias.Add(new(archivo, linea, "La fila no tiene el mismo número de campos que la cabecera."));
                continue;
            }
            var datos = new Dictionary<string, string>(indices.Count, StringComparer.Ordinal);
            foreach (var (columna, indice) in indices) datos.Add(columna, valores[indice].Trim());
            filas.Add(new FilaCsv(linea, datos));
        }
        return new TablaCsv(archivo, filas);
    }

    private sealed record TablaCsv(string Archivo, IReadOnlyList<FilaCsv> Filas);
    private sealed record FilaCsv(long Linea, IReadOnlyDictionary<string, string> Valores)
    {
        public string this[string campo] => Valores.GetValueOrDefault(campo) ?? "";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();

    [GeneratedRegex(@"^[+0-9 ()\-.]+$")]
    private static partial Regex FormatoTelefono();
}
