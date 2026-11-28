using System.Diagnostics.CodeAnalysis;
using CTMS.AdapterModels;
using CTMS.EntityModel.Models;
using Riok.Mapperly.Abstractions;

namespace CTMS.Mappers;

/// <summary>
/// Patient ↔ PatientAdapterModel（Mapperly 編譯期產生，取代 AutoMapper）
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class PatientMapper
{
    // 以下欄位在資料表沒有對應欄位，由畫面或 JsonData 解析後另行填入（與 AutoMapper 時期行為相同：維持預設值）
    [MapperIgnoreTarget(nameof(PatientAdapterModel.收案日期))]
    [MapperIgnoreTarget(nameof(PatientAdapterModel.期別))]
    [MapperIgnoreTarget(nameof(PatientAdapterModel.組別中文))]
    [MapperIgnoreTarget(nameof(PatientAdapterModel.SubjectNo))]
    [return: NotNullIfNotNull(nameof(source))]
    public static partial PatientAdapterModel? ToModel(Patient? source);

    public static partial List<PatientAdapterModel> ToModels(IEnumerable<Patient> source);

    [return: NotNullIfNotNull(nameof(source))]
    public static partial Patient? ToEntity(PatientAdapterModel? source);
}
