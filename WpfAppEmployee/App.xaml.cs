using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.IO;
using Microsoft.Data.Sqlite;

namespace WpfAppEmployee
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        // Глобальное хранилище сессии пользователя
        public static int? CurrentUserId { get; set; } = null;
        
        // Запуск приложения
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection(); // Настройка контейнера зависимостей

            // Сборка конфигурации
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // Регистрация БД
            services.AddDbContext<AppDbContext>(options =>
            {
                var connectionString = configuration.GetConnectionString("DefaultConnection");

                var builder = new SqliteConnectionStringBuilder(connectionString);
                var relativePath = builder.DataSource;

                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var projectDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\"));

                var absoluteDbPath = Path.GetFullPath(Path.Combine(projectDir, relativePath));

                builder.DataSource = absoluteDbPath;

                options.UseSqlite(builder.ConnectionString);
            });

            services.AddSingleton(new ImageBBService("xxxxxxx")); // Ваш API подключения к аккаунту облачного сервиса

            ServiceProvider = services.BuildServiceProvider();

            var loginWindow = new LoginWindow(ServiceProvider.GetRequiredService<AppDbContext>());
            loginWindow.Show();
        }
    }
}

// Создание базовых пользователей в системе при начальном запуске  
/*protected override async void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);

    var services = new ServiceCollection();
    var configuration = new ConfigurationBuilder()
        .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .Build();

    services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(configuration.GetConnectionString("DefaultConnection")));

    ServiceProvider = services.BuildServiceProvider();

    using (var scope = ServiceProvider.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.MigrateAsync();

        await DbSeeder.SeedAsync(context);
    }

    var loginWindow = new LoginWindow(ServiceProvider.GetRequiredService<AppDbContext>());
    loginWindow.Show();
}*/