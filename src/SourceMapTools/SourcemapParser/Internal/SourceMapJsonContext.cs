using System.Text.Json.Serialization;
using SourcemapToolkit.SourcemapParser;

namespace SourcemapTools.SourcemapParser.Internal;

/// <summary>Source-generated JSON metadata: reflection is not available in applications published with NativeAOT.</summary>
[JsonSourceGenerationOptions(RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(SourceMap))]
[JsonSerializable(typeof(SourceMapJson))]
internal sealed partial class SourceMapJsonContext : JsonSerializerContext;
