// .NET 6+
// Reportería de un grafo de vuelos: visualizar aeropuertos (vértices),
// vuelos (aristas) y lista de adyacencia. Exporta reporte .txt.
// SIN algoritmos de caminos: solo consulta/visualización.

using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

class Flight
{
    public string Origin { get; init; } = "";
    public string Destination { get; init; } = "";
    public double Price { get; init; }
    public string Airline { get; init; } = "";
    public string Departs { get; init; } = "";
    public string Arrives { get; init; } = "";
}

class FlightGraph
{
    // Lista de adyacencia: origen -> lista de vuelos (aristas dirigidas)
    private readonly Dictionary<string, List<Flight>> _adj = new(StringComparer.OrdinalIgnoreCase);

    public void AddFlight(Flight f)
    {
        if (!_adj.ContainsKey(f.Origin)) _adj[f.Origin] = new List<Flight>();
        _adj[f.Origin].Add(f);
        // Asegura que el destino exista como vértice (aunque no tenga salidas)
        if (!_adj.ContainsKey(f.Destination)) _adj[f.Destination] = new List<Flight>();
    }

    public IEnumerable<string> Airports() => _adj.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase);

    public IEnumerable<Flight> AllFlights()
        => _adj.Values.SelectMany(v => v)
            .OrderBy(f => f.Origin).ThenBy(f => f.Destination).ThenBy(f => f.Price);

    public int VertexCount() => _adj.Count;
    public int EdgeCount() => _adj.Values.Sum(l => l.Count);

    public Dictionary<string, List<Flight>> GetAdjacency() => _adj;

    public static FlightGraph FromCsv(string path)
    {
        // CSV con encabezado: origen,destino,precio,aerolinea,salida,llegada
        var g = new FlightGraph();
        using var sr = new StreamReader(path, Encoding.UTF8);
        string? header = sr.ReadLine();
        if (header == null) throw new InvalidOperationException("CSV vacío.");
        var cols = header.Split(',');
        int iOr = IndexOf(cols, "origen");
        int iDe = IndexOf(cols, "destino");
        int iPr = IndexOf(cols, "precio");
        int iAe = IndexOf(cols, "aerolinea");
        int iSa = IndexOf(cols, "salida");
        int iLl = IndexOf(cols, "llegada");
        if (iOr < 0 || iDe < 0 || iPr < 0)
            throw new InvalidOperationException("Encabezado debe incluir al menos: origen,destino,precio");

        string? line;
        var culture = CultureInfo.InvariantCulture;
        while ((line = sr.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = SplitCsvLine(line);
            if (parts.Length < cols.Length) Array.Resize(ref parts, cols.Length);

            var f = new Flight
            {
                Origin = parts[iOr].Trim(),
                Destination = parts[iDe].Trim(),
                Price = double.Parse(parts[iPr].Trim(), culture),
                Airline = iAe >= 0 ? parts[iAe].Trim() : "",
                Departs = iSa >= 0 ? parts[iSa].Trim() : "",
                Arrives = iLl >= 0 ? parts[iLl].Trim() : ""
            };
            g.AddFlight(f);
        }
        return g;

        static int IndexOf(string[] cols, string name)
            => Array.FindIndex(cols, c => c.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    // Soporta valores entre comillas con comas internas
    private static string[] SplitCsvLine(string line)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (ch == '\"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '\"') { sb.Append('\"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if (ch == ',' && !inQuotes)
            {
                res.Add(sb.ToString()); sb.Clear();
            }
            else sb.Append(ch);
        }
        res.Add(sb.ToString());
        return res.ToArray();
    }
}

static class Reporter
{
    public static void PrintAirports(FlightGraph g)
    {
        var airports = g.Airports().ToList();
        Console.WriteLine($"\nAeropuertos (|V|={airports.Count}):");
        Console.WriteLine(new string('-', 32));
        foreach (var a in airports) Console.WriteLine($"- {a}");
    }

    public static void PrintFlightsTable(IEnumerable<Flight> flights, int totalEdges)
    {
        Console.WriteLine("\nVuelos (aristas):");
        Console.WriteLine(new string('-', 88));
        Console.WriteLine($"{"Origen",-6} {"Destino",-7} {"Precio",9}  {"Aerolínea",-14} {"Salida",-7} {"Llegada",-7}");
        Console.WriteLine(new string('-', 88));
        foreach (var f in flights)
            Console.WriteLine($"{f.Origin,-6} {f.Destination,-7} {f.Price,9:0.00}  {Trunc(f.Airline,14),-14} {Trunc(f.Departs,7),-7} {Trunc(f.Arrives,7),-7}");
        Console.WriteLine(new string('-', 88));
        Console.WriteLine($"Total: {totalEdges} vuelos");
    }

    public static void PrintAdjacency(FlightGraph g)
    {
        Console.WriteLine("\nLista de adyacencia (estructura del grafo):");
        Console.WriteLine(new string('-', 88));
        foreach (var kv in g.GetAdjacency().OrderBy(k => k.Key))
        {
            var edges = kv.Value.Select(v => $"{v.Destination}(${v.Price:0.00})");
            Console.WriteLine($"{kv.Key} -> [{string.Join(", ", edges)}]");
        }
    }

    public static void ExportTxtReport(FlightGraph g, string path)
    {
        var sb = new StringBuilder();
        var airports = g.Airports().ToList();
        var edges = g.AllFlights().ToList();

        sb.AppendLine("=== Reporte del Grafo de Vuelos ===");
        sb.AppendLine($"Fecha: {DateTime.Now}");
        sb.AppendLine($"Aeropuertos (|V|): {airports.Count}");
        sb.AppendLine($"Vuelos (|E|): {edges.Count}");
        sb.AppendLine();

        sb.AppendLine("Aeropuertos:");
        foreach (var a in airports) sb.AppendLine($"- {a}");
        sb.AppendLine();

        sb.AppendLine("Vuelos:");
        sb.AppendLine("Origen,Destino,Precio,Aerolinea,Salida,Llegada");
        foreach (var f in edges)
            sb.AppendLine($"{f.Origin},{f.Destination},{f.Price:0.00},{f.Airline},{f.Departs},{f.Arrives}");
        sb.AppendLine();

        sb.AppendLine("Lista de adyacencia:");
        foreach (var kv in g.GetAdjacency().OrderBy(k => k.Key))
        {
            var line = $"{kv.Key} -> [{string.Join(", ", kv.Value.Select(v => $"{v.Destination}(${v.Price:0.00})"))}]";
            sb.AppendLine(line);
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static string Trunc(string s, int n) => string.IsNullOrEmpty(s) ? s : (s.Length <= n ? s : s[..(n - 1)] + "…");
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        FlightGraph graph = BuildDemoGraph(); // Datos demo para visualizar

        while (true)
        {
            Console.WriteLine("\n=== Reportería del Grafo de Vuelos ===");
            Console.WriteLine("1) Cargar datos DEMO");
            Console.WriteLine("2) Cargar desde CSV (origen,destino,precio,aerolinea,salida,llegada)");
            Console.WriteLine("3) Ver aeropuertos (vértices)");
            Console.WriteLine("4) Ver vuelos (aristas) en tabla");
            Console.WriteLine("5) Ver lista de adyacencia");
            Console.WriteLine("6) Exportar REPORTE .txt");
            Console.WriteLine("7) Salir");
            Console.Write("Opción: ");

            var op = Console.ReadLine();
            if (op == "1")
            {
                graph = BuildDemoGraph();
                Console.WriteLine("✓ DEMO cargado.");
            }
            else if (op == "2")
            {
                Console.Write("Ruta del CSV: ");
                var p = Console.ReadLine() ?? "";
                try { graph = FlightGraph.FromCsv(p); Console.WriteLine("✓ CSV cargado."); }
                catch (Exception ex) { Console.WriteLine("✗ Error: " + ex.Message); }
            }
            else if (op == "3")
            {
                Reporter.PrintAirports(graph);
                Console.WriteLine($"\nMétricas: |V|={graph.VertexCount()}  |E|={graph.EdgeCount()}");
            }
            else if (op == "4")
            {
                Reporter.PrintFlightsTable(graph.AllFlights(), graph.EdgeCount());
            }
            else if (op == "5")
            {
                Reporter.PrintAdjacency(graph);
            }
            else if (op == "6")
            {
                Console.Write("Nombre archivo (ej. reporte_vuelos.txt): ");
                var path = Console.ReadLine() ?? "reporte_vuelos.txt";
                try { Reporter.ExportTxtReport(graph, path); Console.WriteLine($"✓ Generado: {Path.GetFullPath(path)}"); }
                catch (Exception ex) { Console.WriteLine("✗ Error: " + ex.Message); }
            }
            else if (op == "7" || string.IsNullOrWhiteSpace(op)) break;
            else Console.WriteLine("Opción no válida.");
        }
    }

    static FlightGraph BuildDemoGraph()
    {
        var g = new FlightGraph();
        void Add(string u, string v, double w, string a="", string s="", string l="")
            => g.AddFlight(new Flight{ Origin=u, Destination=v, Price=w, Airline=a, Departs=s, Arrives=l });

        // DEMO (solo para visualización/consulta)
        Add("UIO","GYE",55,"Avianca","07:00","07:50");
        Add("UIO","CUE",70,"Latam","06:30","07:25");
        Add("CUE","GYE",30,"Latam","08:10","08:55");
        Add("GYE","SCY",120,"TAME","09:40","11:10");
        Add("UIO","SCY",230,"AeroGal","06:00","08:00");
        Add("CUE","SCY",150,"Latam","09:00","10:50");
        Add("GYE","UIO",50,"Avianca","18:00","18:50");
        Add("UIO","MEC",60,"Latam","09:15","10:05");
        Add("MEC","GYE",35,"Latam","10:40","11:25");
        Add("MEC","SCY",140,"Avianca","12:00","13:40");
        return g;
    }
}

/*
=== CSV de ejemplo (opcional: guarda como vuelos.csv) ===
origen,destino,precio,aerolinea,salida,llegada
UIO,GYE,55,Avianca,07:00,07:50
UIO,CUE,70,Latam,06:30,07:25
CUE,GYE,30,Latam,08:10,08:55
GYE,SCY,120,TAME,09:40,11:10
UIO,SCY,230,AeroGal,06:00,08:00
CUE,SCY,150,Latam,09:00,10:50
GYE,UIO,50,Avianca,18:00,18:50
UIO,MEC,60,Latam,09:15,10:05
MEC,GYE,35,Latam,10:40,11:25
MEC,SCY,140,Avianca,12:00,13:40
*/  
