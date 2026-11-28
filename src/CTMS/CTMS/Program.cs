using AIAgent.Models;

using AIAgent.Services;

using CTMS.AdapterModels;

using CTMS.Business.Events;

using CTMS.Business.Helpers;

using CTMS.Business.Services;

using CTMS.Business.Services.Ants;

using CTMS.Business.Services.ClinicalInformation;

using CTMS.Business.Services.Dicoms;

using CTMS.Components;

using CTMS.DataModel.Dtos;

using CTMS.DataModel.Models;

using CTMS.DataModel.Models.Systems;

using CTMS.EntityModel;

using CTMS.EntityModel.Models;

using CTMS.Filters;

using CTMS.Helper;

using CTMS.Middlewares;

using CTMS.Services;

using CTMS.Share.Helpers;

using CTMS.ViewModels;

using Microsoft.AspNetCore.Http.Features;

using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.FileProviders;

using Microsoft.OpenApi;

using MudBlazor.Services;

using NLog;

using NLog.Web;

using Prism.Events;

using SyncExcel.Services;

using Syncfusion.Blazor;


namespace CTMS

{

    public class Program

    {


        public static void Main(string[] args)

        {

            var logger = NLogBuilder.ConfigureNLog("nlog.config").GetCurrentClassLogger();

            try

            {

                var builder = WebApplication.CreateBuilder(args);


                builder.Logging.ClearProviders();

                builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace);

                builder.Host.UseNLog();


                // Syncfusion 授權金鑰綁定主版本（目前套件為 28.x），升級主版本時要同步更換 appsettings.json 的金鑰
                Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(
                    builder.Configuration[$"{MagicObjectHelper.CTMSSettings}:SyncfusionLicenseKey"]);

                builder.Services.AddAntDesign();


                builder.WebHost.ConfigureKestrel(options =>

                {
                    // 這邊設定單次請求可允許的最長大小（下例為 200 MB）

                    options.Limits.MaxRequestBodySize = 200_000_000;

                });


                builder.Services.AddControllers();

                builder.Services.AddCascadingAuthenticationState();

                // FormOptions 最大多組件上傳大小設定

                builder.Services.Configure<FormOptions>(options =>

                {
                    // 這邊設定整個 multipart/form-data 的上限（下例為 200 MB）

                    options.MultipartBodyLengthLimit = 200_000_000;

                });

                // Add services to the container.

                builder.Services.AddRazorComponents()

                    .AddInteractiveServerComponents();

                builder.Services.AddMudServices();

                builder.Services.AddSyncfusionBlazor();

                #region EF Core 宣告

                var ctmsSettings = builder.Configuration

                    .GetSection(nameof(CTMSSettings))

                    .Get<CTMSSettings>();

                var SQLiteDefaultConnection = ctmsSettings.ConnectionStrings.SQLiteDefaultConnection;


                builder.Services.AddDbContext<BackendDBContext>(options =>

                    options.UseSqlite(SQLiteDefaultConnection),

                    ServiceLifetime.Scoped);

                #endregion

                #region 加入使用 Cookie & JWT 認證需要的宣告

                builder.Services.Configure<CookiePolicyOptions>(options =>

                {

                    options.CheckConsentNeeded = context => true;

                    options.MinimumSameSitePolicy = Microsoft.AspNetCore.Http.SameSiteMode.None;

                });

                builder.Services.AddAuthentication(MagicObjectHelper.CookieScheme)

                    .AddCookie(MagicObjectHelper.CookieScheme, options =>

                    {

                        options.ExpireTimeSpan = TimeSpan.FromDays(2);
                        options.SlidingExpiration = true;  // 若使用者持續活動，會自動延長過期時間

                    });

                #endregion

                #region 註冊專案客制用的服務

                builder.Services.AddTransient<OperationHistoryTraceContentService>();

                builder.Services.AddTransient<OperationHistoryTraceService>();

                builder.Services.AddTransient<MyNoteService>();

                builder.Services.AddTransient<Main臨床資料HelperService>();

                builder.Services.AddTransient<BrowsePatientService>();

                builder.Services.AddTransient<GptService>();

                builder.Services.AddTransient<TranscationResultHelper>();

                builder.Services.AddTransient<AuthenticationStateHelper>();

                builder.Services.AddScoped<RegisterModelService>();

                builder.Services.AddScoped<ApiConditionService>();
                builder.Services.AddScoped<NckuhApiService>();
                builder.Services.AddScoped<RequestInfoService>();

                builder.Services.AddScoped<CurrentUserService>();

                builder.Services.AddScoped<CurrentProject>();

                builder.Services.AddScoped<SurveyTabDisplayHelper>();

                builder.Services.AddScoped<VisitCodeHelper>();

                builder.Services.AddScoped<VisitCodeCollectionHelper>();

                builder.Services.AddScoped<DashboardService>();

                builder.Services.AddScoped<EnrollmentProgressService>();

                builder.Services.AddScoped<SystemMaintainServices>();

                builder.Services.AddTransient<RolePermissionService>();

                builder.Services.AddHttpContextAccessor();

                builder.Services.AddSingleton<RequestInformation>();

                builder.Services.AddScoped<IEventAggregator, EventAggregator>();


                builder.Services.AddTransient<MyUserServiceLogin>();

                builder.Services.AddTransient<DropDownListDataService>();

                builder.Services.AddTransient<BloodExameService>();

                builder.Services.AddTransient<SurveyService>();

                builder.Services.AddTransient<SideEffectsService>();

                builder.Services.AddTransient<SurveySideEffectsService>();

                builder.Services.AddScoped<CancerStageService>();

                builder.Services.AddScoped<BrowseSearchingService>();

                builder.Services.AddScoped<DicomService>();

                builder.Services.AddScoped<NeedChangePasswordSessionService>();

                builder.Services.AddTransient<RandomListService>();

                builder.Services.AddTransient<SubjectNoGeneratorService>();

                builder.Services.AddTransient<SubjectNoHelper>();

                builder.Services.AddTransient<AIIntegrateService>();

                builder.Services.AddTransient<AgentService>();

                builder.Services.AddTransient<PatientAIInfoService>();

                builder.Services.AddTransient<Phase1Phase2Service>();

                builder.Services.AddTransient<DirectoryHelperService>();

                builder.Services.AddTransient<RiskAssessmentExcelService>();

                builder.Services.AddTransient<InputCsvService>();

                builder.Services.AddTransient<TestingServerHelper>();

                builder.Services.AddTransient<RandomGroupingService>();

                builder.Services.AddTransient<ZipToolService>();

                builder.Services.AddTransient<SendEmailService>();
                builder.Services.AddTransient<PatientCsvExportService>();
                builder.Services.AddTransient<PatientSingleRowCsvExportService>();
                builder.Services.AddTransient<PatientSurveyCsvExportService>();


                #region MyUser

                builder.Services.AddScoped<MyUserService>();

                builder.Services.AddScoped<MyUserViewModel>();

                builder.Services.AddScoped<MyUserAdapterModel>();

                builder.Services.AddScoped<MyUser>();

                builder.Services.AddScoped<MyUserDto>();

                #endregion


                #region OperationHistoryTrace

                builder.Services.AddTransient<OperationHistoryTraceService>();

                builder.Services.AddTransient<OperationHistoryTraceViewModel>();

                builder.Services.AddTransient<OperationHistoryTraceAdapterModel>();

                builder.Services.AddTransient<OperationHistoryTrace>();

                builder.Services.AddTransient<OperationHistoryTraceDto>();

                #endregion


                #region Project

                builder.Services.AddTransient<ProjectService>();

                builder.Services.AddTransient<ProjectViewModel>();

                builder.Services.AddTransient<ProjectAdapterModel>();

                builder.Services.AddTransient<Project>();

                builder.Services.AddTransient<ProjectDto>();

                #endregion


                #region RoleView

                builder.Services.AddTransient<RoleViewService>();

                builder.Services.AddTransient<RoleViewViewModel>();

                builder.Services.AddTransient<RoleViewAdapterModel>();

                builder.Services.AddTransient<RoleView>();

                builder.Services.AddTransient<RoleViewDto>();

                #endregion


                #region RoleViewDetail

                builder.Services.AddTransient<RoleViewDetailService>();

                builder.Services.AddTransient<RoleViewDetailViewModel>();

                builder.Services.AddTransient<RoleViewDetailAdapterModel>();

                builder.Services.AddTransient<RoleViewDetail>();

                builder.Services.AddTransient<RoleViewDetailDto>();

                #endregion


                #region Patient

                builder.Services.AddScoped<PatientService>();

                builder.Services.AddTransient<PatientViewModel>();

                builder.Services.AddTransient<PatientAdapterModel>();

                builder.Services.AddTransient<Patient>();

                builder.Services.AddTransient<PatientDto>();

                #endregion

                #endregion

                #region 加入設定強型別注入宣告

                builder.Services.Configure<CTMSSettings>(builder.Configuration

                    .GetSection(MagicObjectHelper.CTMSSettings));

                builder.Services.Configure<Agentsetting>(builder.Configuration

            .GetSection(MagicObjectHelper.Agentsetting));

                builder.Services.Configure<ExportApiSettings>(builder.Configuration

                    .GetSection(MagicObjectHelper.ExportApiSettings));

                #endregion

                #region 資料匯出 API 的 Swagger 文件（僅開發環境或 Swagger:EnabledInProduction=true 時開放）

                builder.Services.AddEndpointsApiExplorer();

                builder.Services.AddSwaggerGen(options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Title = "CTMS 資料匯出 API",
                        Version = "v1",
                        Description = "唯讀匯出 API，需在 HTTP Header X-Api-Key 帶入 appsettings.json ExportApi:Keys 中啟用的金鑰。"
                    });
                    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                    {
                        Name = ApiKeyAuthorizeAttribute.HeaderName,
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Header,
                        Description = "請輸入 API Key。"
                    });
                    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecuritySchemeReference("ApiKey", document),
                            new List<string>()
                        }
                    });
                });

                #endregion


                var app = builder.Build();

                #region 檢查資料匯出 API 金鑰強度

                ExportApiSettings exportApiSettings = app.Configuration
                    .GetSection(MagicObjectHelper.ExportApiSettings).Get<ExportApiSettings>() ?? new();
                foreach (ApiKeyEntry weakKey in exportApiSettings.Keys
                    .Where(x => x.Enabled && !string.IsNullOrEmpty(x.Key) && x.Key.Length < 32))
                {
                    logger.Warn($"資料匯出 API 金鑰「{weakKey.Name}」長度不足 32 字元，建議改用更長的亂數金鑰");
                }

                #endregion

                #region 資料庫的 Migration

                //if (!app.Environment.IsDevelopment())

                {

                    using var scope = app.Services.CreateScope();

                    using var dbContext = scope.ServiceProvider.GetRequiredService<BackendDBContext>();

                    dbContext.Database.Migrate();


                    Project projectItemNew = null;

                    RoleView roleViewItemNew = null;

                    #region 是否有存在的專案定義

                    var projectItem = dbContext.Project

                        .FirstOrDefault(x => x.Name == MagicObjectHelper.預設專案);

                    if (projectItem == null)

                    {

                        projectItemNew = new Project()

                        {

                            Name = MagicObjectHelper.預設專案,

                        };

                        dbContext.Project.Add(projectItemNew);

                        dbContext.SaveChanges();

                    }


                    #endregion

                    #region 是否有存在的角色檢視定義

                    var roleViewItem = dbContext.RoleView

                        .FirstOrDefault(x => x.Name == MagicObjectHelper.預設角色);

                    RolePermissionService RolePermissionService = scope

                        .ServiceProvider

                        .GetRequiredService<RolePermissionService>();

                    var allPermissionJson = RolePermissionService

                        .GetRolePermissionAllNameToJson();

                    if (roleViewItem == null)

                    {

                        roleViewItemNew = new RoleView()

                        {

                            Name = MagicObjectHelper.預設角色,

                            TabViewJson = allPermissionJson

                        };

                        dbContext.RoleView.Add(roleViewItemNew);

                        dbContext.SaveChanges();

                    }

                    else

                    {

                        roleViewItem.TabViewJson = allPermissionJson;

                        dbContext.SaveChanges();

                    }


                    roleViewItem = dbContext.RoleView

                        .FirstOrDefault(x => x.Name == MagicObjectHelper.預設新建帳號角色);

                    allPermissionJson = RolePermissionService
                        .Get預設新建帳號角色ToJson();

                    if (roleViewItem == null)

                    {

                        roleViewItemNew = new RoleView()

                        {

                            Name = MagicObjectHelper.預設新建帳號角色,

                            TabViewJson = allPermissionJson

                        };

                        dbContext.RoleView.Add(roleViewItemNew);

                        dbContext.SaveChanges();

                    }

                    else

                    {

                        roleViewItem.TabViewJson = allPermissionJson;

                        dbContext.SaveChanges();

                    }


                    #endregion

                    #region 建立預設的 RoleViewProject

                    if (projectItemNew != null && roleViewItemNew != null)

                    {

                        var roleViewProjectItem = dbContext.RoleViewProject

                            .FirstOrDefault(x => x.ProjectId == projectItemNew.Id &&

                            x.RoleViewId == roleViewItemNew.Id);

                        if (roleViewProjectItem == null)

                        {

                            var roleViewProjectItemNew = new RoleViewProject()

                            {

                                ProjectId = projectItemNew.Id,

                                RoleViewId = roleViewItemNew.Id,

                            };

                            dbContext.RoleViewProject.Add(roleViewProjectItemNew);

                            dbContext.SaveChanges();

                        }

                    }

                    #endregion

                    #region 產生預設帳號

                    var support = dbContext.MyUser

                        .FirstOrDefault(x => x.Account == MagicObjectHelper.開發者帳號);


                    if (support == null)

                    {

                        support = new MyUser()

                        {

                            Account = MagicObjectHelper.開發者帳號,

                            //Password = MagicObjectHelper.開發者帳號,

                            Name = MagicObjectHelper.開發者帳號,

                            Email = MagicObjectHelper.開發者帳號,

                            IsAdmin = true,

                            Salt = Guid.NewGuid().ToString(),

                            Status = true,

                            RoleViewId = roleViewItemNew.Id,

                            RoleJson = "[]",

                        };

                        support.Password =

                            PasswordHelper.GetPasswordSHA(support.Salt, MagicObjectHelper.開發者帳號);


                        dbContext.MyUser.Add(support);

                        dbContext.SaveChanges();

                    }

                    else

                    {

                        support.Password =

                            PasswordHelper.GetPasswordSHA(support.Salt, MagicObjectHelper.開發者帳號);

                        support.IsAdmin = true;

                        if (roleViewItemNew != null)

                            support.RoleViewId = roleViewItemNew.Id;

                        else

                            support.RoleViewId = roleViewItem.Id;

                        dbContext.SaveChanges();

                    }

                    #endregion

                    #region 更新沒有 RowView 的紀錄

                    //var Athletes = dbContext.Athlete

                    //    .AsNoTracking()

                    //    .Where(x => x.ProjectId == null)

                    //    .ToList();

                    //foreach (var item in Athletes)

                    //{

                    //    if(projectItemNew != null)

                    //        item.ProjectId = projectItemNew.Id;

                    //    else

                    //        item.ProjectId = projectItem.Id;

                    //    dbContext.Athlete.Update(item);

                    //}

                    //dbContext.SaveChanges();

                    #endregion

                    #region Patient 的狀態給予預設值
                    var Patients = dbContext.Patient

                        .AsNoTracking()

                        .Where(x => string.IsNullOrEmpty(x.狀態))

                        .ToList();

                    foreach (var item in Patients)

                    {

                        item.狀態 = MagicObjectHelper.Patient狀態_收案;

                        dbContext.Patient.Update(item);

                    }

                    dbContext.SaveChanges();

                    #endregion


                }

                #endregion


                app.UseMiddleware<RequestLoggingMiddleware>();


                // Configure the HTTP request pipeline.

                if (!app.Environment.IsDevelopment())

                {

                    app.UseExceptionHandler("/Error");

                    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.

                    app.UseHsts();

                }


                //app.UseHttpsRedirection();


                app.UseStaticFiles();

                app.UseStaticFiles(new StaticFileOptions

                {

                    FileProvider = new PhysicalFileProvider(

               Path.Combine(builder.Environment.ContentRootPath, "UploadFiles")),

                    RequestPath = "/UploadFiles"

                });

                app.UseStaticFiles(new StaticFileOptions

                {

                    FileProvider = new PhysicalFileProvider(

               Path.Combine(builder.Environment.ContentRootPath, "DownloadFiles")),

                    RequestPath = "/DownloadFiles"

                });

                app.UseStaticFiles(new StaticFileOptions

                {

                    FileProvider = new PhysicalFileProvider(

               Path.Combine(builder.Environment.ContentRootPath, "PdfFiles")),

                    RequestPath = "/PdfFiles"

                });

                app.UseAntiforgery();

                if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:EnabledInProduction"))
                {
                    app.UseSwagger();

                    app.UseSwaggerUI(options =>
                    {
                        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CTMS 資料匯出 API v1");
                    });
                }


                //app.UseAuthentication();

                //app.UseAuthorization();


                app.MapControllers();

                app.MapRazorComponents<App>()

                    .AddInteractiveServerRenderMode();


                app.Run();

            }

            catch (Exception ex)

            {

                logger.Error(ex, "Stopped program because of an exception");

                throw;

            }

            finally

            {

                LogManager.Shutdown();

            }

        }

    }

}

