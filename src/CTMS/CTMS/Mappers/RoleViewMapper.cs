using System.Diagnostics.CodeAnalysis;
using CTMS.AdapterModels;
using CTMS.EntityModel.Models;
using Riok.Mapperly.Abstractions;

namespace CTMS.Mappers;

/// <summary>
/// RoleView ↔ RoleViewAdapterModel（Mapperly 編譯期產生，取代 AutoMapper）
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class RoleViewMapper
{
    // RolePermission 由服務層解析 TabViewJson 後填入
    [MapperIgnoreTarget(nameof(RoleViewAdapterModel.RolePermission))]
    [return: NotNullIfNotNull(nameof(source))]
    public static partial RoleViewAdapterModel? ToModel(RoleView? source);

    public static partial List<RoleViewAdapterModel> ToModels(IEnumerable<RoleView> source);

    [return: NotNullIfNotNull(nameof(source))]
    public static partial RoleView? ToEntity(RoleViewAdapterModel? source);
}
