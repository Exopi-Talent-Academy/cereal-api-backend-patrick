using CerealApi.Models;
using CerealApi.Models.Enums;
using Npgsql;
using System.Text;
using System.Text.Json;
using System.Globalization;

namespace CerealApi.Repository
{
    public class CerealQueries(NpgsqlDataSource dataSource) : ICerealQueries
    {
        public async Task<IEnumerable<Cereal>> GetCerealsAsync(Guid? id)
        {
            var cereals = new List<Cereal>();
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = connection.CreateCommand();
            if (id.HasValue)
            {
                command.CommandText = "SELECT * FROM cereals WHERE id = @id";
                command.Parameters.AddWithValue("id", id);
            }
            else
            {
                command.CommandText = "SELECT * FROM cereals";
            }
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var cereal = new Cereal
                {
                    id = reader.GetGuid(reader.GetOrdinal("id")),
                    Name = reader.GetString(reader.GetOrdinal("name")),
                    Mfr = reader.GetString(reader.GetOrdinal("mfr")),
                    Type = reader.GetString(reader.GetOrdinal("type")),
                    Calories = reader.GetInt32(reader.GetOrdinal("calories")),
                    Protein = reader.GetInt32(reader.GetOrdinal("protein")),
                    Fat = reader.GetInt32(reader.GetOrdinal("fat")),
                    Sodium = reader.GetInt32(reader.GetOrdinal("sodium")),
                    Fiber = reader.GetFloat(reader.GetOrdinal("fiber")),
                    Carbo = reader.GetFloat(reader.GetOrdinal("carbo")),
                    Sugars = reader.GetInt32(reader.GetOrdinal("sugars")),
                    Potass = reader.GetInt32(reader.GetOrdinal("potass")),
                    Vitamins = reader.GetInt32(reader.GetOrdinal("vitamins")),
                    Shelf = reader.GetInt32(reader.GetOrdinal("shelf")),
                    Weight = reader.GetFloat(reader.GetOrdinal("weight")),
                    Cups = reader.GetFloat(reader.GetOrdinal("cups")),
                    Rating = reader.IsDBNull(reader.GetOrdinal("rating")) ? null : (float?)reader.GetFloat(reader.GetOrdinal("rating"))
                };
                cereals.Add(cereal);
            }
            return cereals;
        }

        public async Task<IEnumerable<Cereal>> GetCerealsFromFilterAsync(CerealFilterRequest request)
        {

            await using var connection = await dataSource.OpenConnectionAsync();

            await using var command = BuildFilterCommand(request, connection);

            Console.WriteLine($"Executing SQL: {command.CommandText}");
            foreach (NpgsqlParameter parameter in command.Parameters)
            {
                Console.WriteLine($"{parameter.ParameterName} = {parameter.Value}");
            }
            var cereals = new List<Cereal>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var cereal = new Cereal
                {
                    Name = reader.GetString(reader.GetOrdinal("name")),
                    Mfr = reader.GetString(reader.GetOrdinal("mfr")),
                    Type = reader.GetString(reader.GetOrdinal("type")),
                    Calories = reader.GetInt32(reader.GetOrdinal("calories")),
                    Protein = reader.GetInt32(reader.GetOrdinal("protein")),
                    Fat = reader.GetInt32(reader.GetOrdinal("fat")),
                    Sodium = reader.GetInt32(reader.GetOrdinal("sodium")),
                    Fiber = reader.GetFloat(reader.GetOrdinal("fiber")),
                    Carbo = reader.GetFloat(reader.GetOrdinal("carbo")),
                    Sugars = reader.GetInt32(reader.GetOrdinal("sugars")),
                    Potass = reader.GetInt32(reader.GetOrdinal("potass")),
                    Vitamins = reader.GetInt32(reader.GetOrdinal("vitamins")),
                    Shelf = reader.GetInt32(reader.GetOrdinal("shelf")),
                    Weight = reader.GetFloat(reader.GetOrdinal("weight")),
                    Cups = reader.GetFloat(reader.GetOrdinal("cups")),
                    Rating = reader.IsDBNull(reader.GetOrdinal("rating")) ? null : (float?)reader.GetFloat(reader.GetOrdinal("rating"))
                };
                cereals.Add(cereal);
            }
            return cereals;
        }

        public async Task<bool> AddCereal(Cereal cereal)
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = connection.CreateCommand();


            if (cereal.id.HasValue)
            {
                command.CommandText = """
                    UPDATE cereals SET
                    
                    name = @name, mfr = @mfr, type = @type, calories = @calories,
                    protein = @protein, fat = @fat, sodium = @sodium, fiber = @fiber,
                    carbo = @carbo, sugars = @sugars, potass = @potass, vitamins = @vitamins,
                    shelf = @shelf, weight = @weight, cups = @cups, rating = @rating

                    WHERE id = @id
                    """;
                command.Parameters.AddWithValue("id", cereal.id.Value);
                command.Parameters.AddWithValue("name", cereal.Name);
                command.Parameters.AddWithValue("mfr", cereal.Mfr);
                command.Parameters.AddWithValue("type", cereal.Type);
                command.Parameters.AddWithValue("calories", cereal.Calories);
                command.Parameters.AddWithValue("protein", cereal.Protein);
                command.Parameters.AddWithValue("fat", cereal.Fat);
                command.Parameters.AddWithValue("sodium", cereal.Sodium);
                command.Parameters.AddWithValue("fiber", cereal.Fiber);
                command.Parameters.AddWithValue("carbo", cereal.Carbo);
                command.Parameters.AddWithValue("sugars", cereal.Sugars);
                command.Parameters.AddWithValue("potass", cereal.Potass);
                command.Parameters.AddWithValue("vitamins", cereal.Vitamins);
                command.Parameters.AddWithValue("shelf", cereal.Shelf);
                command.Parameters.AddWithValue("weight", cereal.Weight);
                command.Parameters.AddWithValue("cups", cereal.Cups);
                command.Parameters.AddWithValue("rating", cereal.Rating);
            }
            else
            {
                command.CommandText = """
                    INSERT INTO cereals

                    (name, mfr, type, calories, protein, fat, sodium, fiber, carbo, sugars,
                    potass, vitamins, shelf, weight, cups, rating)

                    VALUES (@name, @mfr, @type, @calories, @protein, @fat, @sodium, @fiber,
                    @carbo, @sugars, @potass, @vitamins, @shelf, @weight, @cups, @rating)
                    """;
                command.Parameters.AddWithValue("name", cereal.Name);
                command.Parameters.AddWithValue("mfr", cereal.Mfr);
                command.Parameters.AddWithValue("type", cereal.Type);
                command.Parameters.AddWithValue("calories", cereal.Calories);
                command.Parameters.AddWithValue("protein", cereal.Protein);
                command.Parameters.AddWithValue("fat", cereal.Fat);
                command.Parameters.AddWithValue("sodium", cereal.Sodium);
                command.Parameters.AddWithValue("fiber", cereal.Fiber);
                command.Parameters.AddWithValue("carbo", cereal.Carbo);
                command.Parameters.AddWithValue("sugars", cereal.Sugars);
                command.Parameters.AddWithValue("potass", cereal.Potass);
                command.Parameters.AddWithValue("vitamins", cereal.Vitamins);
                command.Parameters.AddWithValue("shelf", cereal.Shelf);
                command.Parameters.AddWithValue("weight", cereal.Weight);
                command.Parameters.AddWithValue("cups", cereal.Cups);
                command.Parameters.AddWithValue("rating", cereal.Rating);
            }
            bool result = false;
            int rowsAffected = await command.ExecuteNonQueryAsync();
            if (rowsAffected > 0)
            {
                result = true;
            }

            return result;
        }

        public async Task<bool> DeleteCereal(Guid id)
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM cereals WHERE id = @id";
            command.Parameters.AddWithValue("id", id);
            bool result = false;
            int rowsAffected = await command.ExecuteNonQueryAsync();
            if (rowsAffected > 0)
            {
                result = true;
            }
            return result;
        }


        public async Task<User?> RegisterUserAsync(RegisterRequest request)
        {
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            await using var connection = await dataSource.OpenConnectionAsync();

            await using var command = new NpgsqlCommand(
                """
                INSERT INTO users (username, email, password_hash)
                VALUES (@username, @email, @password_hash)
                RETURNING id, username, email;
                """, connection);

            command.Parameters.AddWithValue("username", request.Username);
            command.Parameters.AddWithValue("email", request.Email);
            command.Parameters.AddWithValue("password_hash", passwordHash);

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            return new User
            {
                Id = reader.GetGuid(reader.GetOrdinal("id")),
                Username = reader.GetString(reader.GetOrdinal("username")),
                Email = reader.GetString(reader.GetOrdinal("email"))
            };
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            await using var connection = await dataSource.OpenConnectionAsync();

            await using var command = new NpgsqlCommand(
                """
                SELECT id, username, email, password_hash
                FROM users
                WHERE email = @email;
                """, connection);

            command.Parameters.AddWithValue("email", email);

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            return new User
            {
                Id = reader.GetGuid(reader.GetOrdinal("id")),
                Username = reader.GetString(reader.GetOrdinal("username")),
                Email = reader.GetString(reader.GetOrdinal("email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("password_hash"))
            };
        }


        public async Task AddImageToCereal(Guid id, byte[] imageData)
        {
            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO cereal_images (cereal_id, image)
                VALUES (@cereal_id, @image);
                """, connection);

            command.Parameters.AddWithValue("cereal_id", id);
            command.Parameters.AddWithValue("image", imageData);

            await command.ExecuteNonQueryAsync();
        }

        public async Task<byte[]?> GetImageFromCereal(Guid id)
        {

            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = new NpgsqlCommand(
                """
                SELECT image
                FROM cereal_images
                WHERE cereal_id = @cereal_id;
                """, connection);

            command.Parameters.AddWithValue("cereal_id", id);

            byte[]? image = await command.ExecuteScalarAsync() as byte[];
            return image;
        }







        private static NpgsqlCommand BuildFilterCommand(
          CerealFilterRequest request,
          NpgsqlConnection connection)
        {
            var sql = new StringBuilder("SELECT * FROM cereals");

            var command = new NpgsqlCommand
            {
                Connection = connection
            };

            var conditions = new List<string>();

            int parameterIndex = 0;

            foreach (var filterEntry in request.Filters)
            {
                string requestedColumn = filterEntry.Key;
                CerealFilter filter = filterEntry.Value;

                // Validate column name.
                string sqlColumn = GetSqlColumn(requestedColumn);

                // Validate comparison operator.
                if (!Enum.IsDefined(filter.Filter))
                {
                    throw new ArgumentException(
                        $"Invalid filter operator: {filter.Filter}");
                }

                // Convert enum to SQL operator.
                string sqlOperator = GetSqlOperator(filter.Filter);

                // Generate unique parameter name.
                string parameterName = $"value{parameterIndex}";

                // Add SQL condition.
                conditions.Add(
                    $"{sqlColumn} {sqlOperator} @{parameterName}");

                // Convert JSON value into a C# value.
                object parameterValue = GetParameterValue(requestedColumn, filter.Value);

                // Add parameter.
                command.Parameters.AddWithValue(parameterName, parameterValue);

                parameterIndex++;
            }

            string itemType = null;
            if (request.ItemType.HasValue)
            {
                itemType = request.ItemType.Value.ToString();
            }


            // Combine all conditions using AND.
            if (conditions.Count > 0 || itemType != null)
            {
                sql.Append(" WHERE ");
                if (itemType != null)
                {
                    sql.Append($"type = '{itemType}'");
                    sql.Append(" AND ");
                }
                sql.Append(string.Join(" AND ", conditions));
            }

            command.CommandText = sql.ToString();

            return command;
        }

        private static object GetParameterValue(string column, object value)
        {
            if (value is not JsonElement jsonValue)
                return value;

            string[] numericColumns =
            {
                "calories", "protein", "fat", "sodium",
                "fiber", "carbo", "sugars", "potass",
                "vitamins", "shelf", "weight", "cups", "rating"
            };

            string[] textColumns =
            {
            "name", "mfr", "type"
            };
            
            if (numericColumns.Contains(column))
            {
                if (jsonValue.ValueKind == JsonValueKind.Number)
                {
                    return jsonValue.TryGetInt32(out int intValue)
                        ? intValue
                        : jsonValue.GetDouble();
                }

                if (jsonValue.ValueKind == JsonValueKind.String)
                {
                    string stringValue = jsonValue.GetString()!;

                    if (int.TryParse(stringValue, out int intValue))
                        return intValue;

                    if (double.TryParse(
                        stringValue,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out double doubleValue))
                        return doubleValue;
                }

                throw new ArgumentException(
                    $"Invalid numeric value for column '{column}'.");
            }

            if (textColumns.Contains(column))
            {
                if (jsonValue.ValueKind == JsonValueKind.String)
                    return jsonValue.GetString()!;

                throw new ArgumentException(
                    $"Invalid text value for column '{column}'.");
            }

            throw new ArgumentException($"Unsupported column: {column}");
        }

        private static string GetSqlColumn(string requestedColumn)
        {
            if (!AllowedColumns.TryGetValue(requestedColumn, out string? sqlColumn))
            {
                throw new ArgumentException(
                    $"Filtering by column '{requestedColumn}' is not supported.");
            }

            return sqlColumn;
        }

        private static string GetSqlOperator(FilterOperator filter)
        {

            return filter switch
            {
                FilterOperator.GreaterThanOrEqual => ">=",
                FilterOperator.LessThanOrEqual => "<=",
                FilterOperator.LessThan => "<",
                FilterOperator.GreaterThan => ">",
                FilterOperator.NotEqual => "!=",
                FilterOperator.Equal => "=",

                _ => throw new ArgumentException("Invalid filter operator.")
            };
        }



        private static readonly Dictionary<string, string> AllowedColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            { "name", "name" },
            { "mfr", "mfr" },
            { "type", "type" },
            { "calories", "calories" },
            { "protein", "protein" },
            { "fat", "fat" },
            { "sodium", "sodium" },
            { "fiber", "fiber" },
            { "carbo", "carbo" },
            { "sugars", "sugars" },
            { "potass", "potass" },
            { "vitamins", "vitamins" },
            { "shelf", "shelf" },
            { "weight", "weight" },
            { "cups", "cups" },
            { "rating", "rating" }
        };


    }
}
