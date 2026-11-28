using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;

namespace Glam.Data.Context;

/// <summary>
/// Conexión única (singleton) a MongoDB. El MongoClient es thread-safe y mantiene
/// su propio pool de conexiones, por eso se crea una sola vez para toda la app.
/// </summary>
public sealed class GlamMongoClient
{
    public IMongoClient Client { get; }
    public IMongoDatabase Database { get; }

    /// <summary>
    /// True si el servidor admite transacciones multi-documento (replica set o cluster,
    /// como MongoDB Atlas). En un servidor standalone los cambios se guardan sin transacción.
    /// Se determina en <see cref="MongoInitializer"/> al arrancar.
    /// </summary>
    public bool SoportaTransacciones { get; private set; }

    public GlamMongoClient(string connectionString, string? databaseName = null)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Falta la cadena de conexión de MongoDB (ConnectionStrings:MongoDb).");

        BsonMappings.Registrar();

        MongoUrl url;
        try { url = MongoUrl.Create(connectionString); }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "La cadena de conexión de MongoDB (ConnectionStrings:MongoDb) no es válida. " +
                "Debe empezar con mongodb:// o mongodb+srv://", ex);
        }
        var settings = MongoClientSettings.FromUrl(url);
        settings.ApplicationName ??= "GlamAPI";

        Client = new MongoClient(settings);
        Database = Client.GetDatabase(
            !string.IsNullOrWhiteSpace(databaseName) ? databaseName
            : !string.IsNullOrWhiteSpace(url.DatabaseName) ? url.DatabaseName
            : "GlamDB");
    }

    /// <summary>Verifica la conexión y detecta si hay soporte de transacciones.</summary>
    public async Task ConectarAsync()
    {
        await Database.RunCommandAsync<MongoDB.Bson.BsonDocument>(new MongoDB.Bson.BsonDocument("ping", 1));
        var tipo = Client.Cluster.Description.Type;
        SoportaTransacciones = tipo is ClusterType.ReplicaSet or ClusterType.Sharded or ClusterType.LoadBalanced;
    }
}
