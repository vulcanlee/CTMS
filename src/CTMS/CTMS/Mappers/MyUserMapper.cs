using System.Diagnostics.CodeAnalysis;
using CTMS.AdapterModels;
using CTMS.DataModel.Models;
using CTMS.EntityModel.Models;
using Riok.Mapperly.Abstractions;

namespace CTMS.Mappers;

/// <summary>
/// MyUser ↔ MyUserAdapterModel，以及 MyUserAdapterModel → CurrentUser（Mapperly 編譯期產生，取代 AutoMapper）
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
[UseStaticMapper(typeof(RoleViewMapper))]
public static partial class MyUserMapper
{
    // RoleViewName 由 RoleView.Name 攤平取得（AutoMapper 時期即為自動攤平）
    // PasswordPlaintext、RolePermission 不存於資料表，由畫面或服務層另行填入
    [MapperIgnoreTarget(nameof(MyUserAdapterModel.PasswordPlaintext))]
    [MapperIgnoreTarget(nameof(MyUserAdapterModel.RolePermission))]
    [return: NotNullIfNotNull(nameof(source))]
    public static partial MyUserAdapterModel? ToModel(MyUser? source);

    public static partial List<MyUserAdapterModel> ToModels(IEnumerable<MyUser> source);

    [return: NotNullIfNotNull(nameof(source))]
    public static partial MyUser? ToEntity(MyUserAdapterModel? source);

    // IsAuthenticated、RoleList 由 AuthenticationStateHelper 依登入狀態另行設定
    [MapperIgnoreTarget(nameof(CurrentUser.IsAuthenticated))]
    [MapperIgnoreTarget(nameof(CurrentUser.RoleList))]
    [return: NotNullIfNotNull(nameof(source))]
    public static partial CurrentUser? ToCurrentUser(MyUserAdapterModel? source);
}
