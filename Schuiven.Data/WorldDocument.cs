using MongoDB.Bson.Serialization.Attributes;

namespace Schuiven.Data;

// Shape of a document in the "worlds" collection
[BsonIgnoreExtraElements] // documents contain "at least" these fields, ignore any others
internal sealed class WorldDocument
{
    [BsonId] public string Name { get; set; } = "";
    [BsonElement("order")] public int Order { get; set; }
    [BsonElement("length")] public int Length { get; set; }
    [BsonElement("width")] public int Width { get; set; }
    [BsonElement("map")] public string Map { get; set; } = "";
}