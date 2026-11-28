using System.Diagnostics.CodeAnalysis;
using CTMS.AdapterModels;
using CTMS.EntityModel.Models;
using Riok.Mapperly.Abstractions;

namespace CTMS.Mappers;

/// <summary>
/// OperationHistoryTrace ↔ OperationHistoryTraceAdapterModel（Mapperly 編譯期產生，取代 AutoMapper）
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class OperationHistoryTraceMapper
{
    [return: NotNullIfNotNull(nameof(source))]
    public static partial OperationHistoryTraceAdapterModel? ToModel(OperationHistoryTrace? source);

    public static partial List<OperationHistoryTraceAdapterModel> ToModels(IEnumerable<OperationHistoryTrace> source);

    [return: NotNullIfNotNull(nameof(source))]
    public static partial OperationHistoryTrace? ToEntity(OperationHistoryTraceAdapterModel? source);
}
