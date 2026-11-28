using System.Diagnostics.CodeAnalysis;
using CTMS.AdapterModels;
using CTMS.EntityModel.Models;
using Riok.Mapperly.Abstractions;

namespace CTMS.Mappers;

/// <summary>
/// Project ↔ ProjectAdapterModel（Mapperly 編譯期產生，取代 AutoMapper）
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ProjectMapper
{
    [return: NotNullIfNotNull(nameof(source))]
    public static partial ProjectAdapterModel? ToModel(Project? source);

    public static partial List<ProjectAdapterModel> ToModels(IEnumerable<Project> source);

    [return: NotNullIfNotNull(nameof(source))]
    public static partial Project? ToEntity(ProjectAdapterModel? source);
}
