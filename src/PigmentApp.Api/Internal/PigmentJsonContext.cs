using System.Text.Json;
using System.Text.Json.Serialization;
using PigmentApp.Api.Models;

namespace PigmentApp.Api.Internal;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Application[]))]
[JsonSerializable(typeof(ApplicationSnapshot[]))]
[JsonSerializable(typeof(Block[]))]
[JsonSerializable(typeof(View[]))]
[JsonSerializable(typeof(ImportConfiguration[]))]
[JsonSerializable(typeof(ImportResult))]
[JsonSerializable(typeof(ImportReport))]
[JsonSerializable(typeof(DataFlow[]))]
[JsonSerializable(typeof(DataFlowTriggerResult))]
[JsonSerializable(typeof(DataFlowExecution))]
[JsonSerializable(typeof(PigmentFile))]
[JsonSerializable(typeof(PigmentFilePage))]
[JsonSerializable(typeof(ListExportRequest))]
[JsonSerializable(typeof(MetricExportRequest))]
[JsonSerializable(typeof(TableExportRequest))]
internal sealed partial class PigmentJsonContext : JsonSerializerContext;
