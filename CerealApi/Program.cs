using CerealApi.Repository;
using CerealApi.Services;
using DotNetEnv;
using KanbanBackend.Api.DB;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;
using System.Globalization;
using System.Text;

namespace CerealApi
{
    public class Program
    {
        public async static Task Main(string[] args)
        {

            var envFile = FindEnvironmentFile();
            if (envFile is not null)
                Env.Load(envFile);

            var builder = WebApplication.CreateBuilder(args);



            // Add services to the container.
            builder.Services.AddScoped<ICerealQueries, CerealQueries>();
            builder.Services.AddScoped<CerealService>();
            builder.Services
                .AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(
                        new System.Text.Json.Serialization.JsonStringEnumConverter());
                });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "JWT Bearer authentication."
                });

                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });
            });

            var connectionString = builder.Configuration.GetConnectionString("Cereal")
                ?? throw new InvalidOperationException(
                    "Missing database connection string. Set ConnectionStrings__Cereal in the .env file.");

            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            builder.Services.AddSingleton(dataSourceBuilder.Build());
            builder.Services.AddSingleton<PostgresDatabase>();


            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    string secret = builder.Configuration["Jwt:Secret"]
                        ?? throw new InvalidOperationException("JWT secret is missing.");

                    byte[] key = Convert.FromBase64String(secret);

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],

                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],

                        ValidateLifetime = true,

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(key)
                    };
                });

            builder.Services.AddAuthorization();



            var app = builder.Build();



            var database = app.Services.GetRequiredService<PostgresDatabase>();
            var isDevelopment = app.Environment.IsDevelopment();
            var startupCancellationToken = app.Lifetime.ApplicationStopping;

            string csvPath = null!;
            string sqlPath = null!;
            try
            {
                // Generate SQL seed file
                csvPath = Path.Combine(
                    builder.Environment.ContentRootPath,
                    "cereal.csv");

                sqlPath = Path.Combine(
                    builder.Environment.ContentRootPath,
                    "DataSeed.sql");

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating SQL seed file: {ex.Message}");
            }

            //if (isDevelopment)
            //{
            //    await database.DropTablesAsync(startupCancellationToken);
            //    await database.InitializeAsync(csvPath, sqlPath, startupCancellationToken);
            //}



            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseCors(builder =>
            {
                builder
                    .AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            });
            app.UseHttpsRedirection();
            
            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }

        static string? FindEnvironmentFile()
        {
            foreach (var startPath in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var directory = new DirectoryInfo(startPath); directory is not null; directory = directory.Parent)
                {
                    var candidate = Path.Combine(directory.FullName, ".env");
                    if (File.Exists(candidate))
                        return candidate;
                }
            }

            return null;
        }


        static void GenerateDataSeedFile(string csvPath, string sqlPath)
        {
            File.Delete(sqlPath);
            var lines = File.ReadAllLines(csvPath);

            var sql = new StringBuilder();

            sql.AppendLine("BEGIN;");
            sql.AppendLine();
            sql.AppendLine(
                """
                INSERT INTO cereals (
                    name, mfr, type, calories, protein, fat, sodium,
                    fiber, carbo, sugars, potass, vitamins, shelf,
                    weight, cups, rating
                )
                VALUES
                """);

            var dataRows = lines.Skip(2).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();

            for (int i = 0; i < dataRows.Count; i++)
            {
                var columns = dataRows[i].Split(';');

                if (columns.Length != 16)
                {
                    throw new InvalidOperationException(
                        $"Invalid number of columns on CSV line {i + 3}.");
                }

                string name = EscapeSqlString(columns[0]);
                string mfr = EscapeSqlString(columns[1]);
                string type = EscapeSqlString(columns[2]);

                int calories = int.Parse(columns[3], CultureInfo.InvariantCulture);
                int protein = int.Parse(columns[4], CultureInfo.InvariantCulture);
                int fat = int.Parse(columns[5], CultureInfo.InvariantCulture);
                int sodium = int.Parse(columns[6], CultureInfo.InvariantCulture);

                double fiber = double.Parse(columns[7], CultureInfo.InvariantCulture);
                double carbo = double.Parse(columns[8], CultureInfo.InvariantCulture);

                int sugars = int.Parse(columns[9], CultureInfo.InvariantCulture);
                int potass = int.Parse(columns[10], CultureInfo.InvariantCulture);
                int vitamins = int.Parse(columns[11], CultureInfo.InvariantCulture);
                int shelf = int.Parse(columns[12], CultureInfo.InvariantCulture);

                double weight = double.Parse(columns[13], CultureInfo.InvariantCulture);
                double cups = double.Parse(columns[14], CultureInfo.InvariantCulture);
                double rating = double.Parse(columns[15], CultureInfo.InvariantCulture);

                string values =
                    $"('{name}', '{mfr}', '{type}', " +
                    $"{calories}, {protein}, {fat}, {sodium}, " +
                    $"{fiber.ToString(CultureInfo.InvariantCulture)}, " +
                    $"{carbo.ToString(CultureInfo.InvariantCulture)}, " +
                    $"{sugars}, {potass}, {vitamins}, {shelf}, " +
                    $"{weight.ToString(CultureInfo.InvariantCulture)}, " +
                    $"{cups.ToString(CultureInfo.InvariantCulture)}, " +
                    $"{rating.ToString(CultureInfo.InvariantCulture)})";

                sql.Append(values);

                if (i < dataRows.Count - 1)
                {
                    sql.AppendLine(",");
                }
                else
                {
                    sql.AppendLine(";");
                }
            }

            sql.AppendLine();
            sql.AppendLine("COMMIT;");

            File.WriteAllText(sqlPath, sql.ToString());

            Console.WriteLine($"Generated SQL seed file with {dataRows.Count} cereals.");
        }

        static string EscapeSqlString(string value)
        {
            return value.Replace("'", "''");
        }

    }
}
