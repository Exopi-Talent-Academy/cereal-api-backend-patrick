using Microsoft.AspNetCore.Identity;
using Npgsql;
using System.Globalization;
using System.Text;

namespace KanbanBackend.Api.DB;

public sealed class PostgresDatabase(NpgsqlDataSource dataSource)
{
    public async Task DropTablesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT pg_advisory_xact_lock(7469175431665501304);
            DROP TABLE IF EXISTS cereals, cereal_images;
            """,
            connection,
            transaction);

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

    }

    private static string GenerateCreateTableSql(string csvPath)
    {
        var lines = File.ReadAllLines(csvPath);

        if (lines.Length < 2)
            throw new InvalidOperationException("CSV must contain at least two rows.");

        string[] columnNames = lines[0].Split(';');
        string[] columnTypes = lines[1].Split(';');

        if (columnNames.Length != columnTypes.Length)
            throw new InvalidOperationException(
                "The number of column names does not match the number of column types.");

        var columns = new List<string>
    {
        "id UUID PRIMARY KEY DEFAULT gen_random_uuid()"
    };

        for (int i = 0; i < columnNames.Length; i++)
        {
            string columnName = columnNames[i].Trim();
            string columnType = columnTypes[i].Trim();

            // Only allow simple SQL column names.
            if (!System.Text.RegularExpressions.Regex.IsMatch(
                    columnName, @"^[a-zA-Z_][a-zA-Z0-9_]*$"))
            {
                throw new InvalidOperationException(
                    $"Invalid column name: {columnName}");
            }

            // Prevent conflicts with our generated primary key.
            if (columnName.Equals("id", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The CSV cannot contain a column named 'id'.");
            }

            string sqlType = columnType.ToLowerInvariant() switch
            {
                "string" => "TEXT",
                "categorical" => "TEXT",
                "int" => "INTEGER",
                "float" => "REAL",
                _ => throw new InvalidOperationException(
                    $"Unsupported column type: {columnType}")
            };

            columns.Add($"\"{columnName}\" {sqlType}");
        }

        return $"""
        CREATE TABLE IF NOT EXISTS cereals (
            {string.Join(",\n    ", columns)}
        );

        CREATE TABLE IF NOT EXISTS cereal_images (
            id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
            cereal_id UUID NOT NULL REFERENCES cereals(id) ON DELETE CASCADE,
            image BYTEA NOT NULL
        );
        """;
    }

    public async Task InitializeAsync(string csvPath, string sqlPath, CancellationToken cancellationToken = default)
    {
        StringBuilder sql = new StringBuilder();
        sql.AppendLine(GenerateCreateTableSql(csvPath));
        sql.AppendLine(GenerateDataSeed(csvPath, sqlPath));

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql.ToString(), connection, transaction);

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await connection.ReloadTypesAsync(cancellationToken);
    }

    public async Task TestDataAsync(CancellationToken cancellationToken = default)
    {
        const string email = "test@test.com";
        const string patrickEmail = "fyforpatrick@sygtklam.ew";
        var passwordHasher = new PasswordHasher<string>();
        var passwordHash = passwordHasher.HashPassword(email, "1234");
        var patrickPasswordHash = passwordHasher.HashPassword(patrickEmail, "1234");
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var lockCommand = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(7469175431665501304);",
            connection,
            transaction))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        // Seed test@test.com (Test) as the owner of "test project". password 1234
        // Added Columns: backlog (position 0), to-do, inprogress, and done in that order.
        // Put "test epic" and its child "test feature" in backlog with Critical priority.
        // Label the feature with a red "bug" label and have the owner comment "feature created" on the epic.
        // Create the board only for a newly seeded owner, then ensure Patrick is a member.
        await using (var command = new NpgsqlCommand(
            """
            WITH test_user AS (
                INSERT INTO users (email, password, name)
                VALUES (@email, @password_hash, 'Test')
                ON CONFLICT (email) DO NOTHING
                RETURNING id
            ),
            test_project AS (
                INSERT INTO projects (title, owner_id)
                SELECT 'test project', id FROM test_user
                RETURNING id
            ),
            test_columns AS (
                INSERT INTO board_columns (project_id, title, position)
                SELECT test_project.id, columns.title, columns.position
                FROM test_project
                CROSS JOIN (VALUES ('backlog', 0), ('to-do', 1), ('inprogress', 2), ('done', 3))
                    AS columns(title, position)
                RETURNING id, position
            ),
            test_cards AS (
                INSERT INTO cards (column_id, title, card_type, position, priority)
                SELECT test_columns.id, entries.title, entries.card_type, entries.position, 'critical'::card_priority
                FROM test_columns
                CROSS JOIN (VALUES ('test epic', 'epic'::card_type, 0),
                                   ('test feature', 'feature'::card_type, 1))
                    AS entries(title, card_type, position)
                WHERE test_columns.position = 0
                RETURNING id, card_type
            ),
            test_label AS (
                INSERT INTO labels (project_id, color, worktype)
                SELECT id, '#FF0000', 'bug' FROM test_project
                RETURNING id
            ),
            test_child AS (
                INSERT INTO card_children (card_parent_id, parent_type, card_child_id, child_type)
                SELECT epic.id, epic.card_type, feature.id, feature.card_type
                FROM test_cards AS epic CROSS JOIN test_cards AS feature
                WHERE epic.card_type = 'epic' AND feature.card_type = 'feature'
            ),
            test_card_label AS (
                INSERT INTO card_labels (card_id, label_id)
                SELECT test_cards.id, test_label.id
                FROM test_cards CROSS JOIN test_label
                WHERE test_cards.card_type = 'feature'
            )
            INSERT INTO comments (card_id, text, user_id)
            SELECT test_cards.id, 'feature created', test_user.id
            FROM test_cards CROSS JOIN test_user
            WHERE test_cards.card_type = 'epic';

            INSERT INTO users (email, password, name)
            VALUES (@patrick_email, @patrick_password_hash, 'Patrick')
            ON CONFLICT (email) DO NOTHING;

            INSERT INTO project_members (project_id, user_id, user_name, role)
            SELECT p.id, member.id, member.name, 'user'
            FROM projects p
            JOIN users owner ON owner.id = p.owner_id
            JOIN users member ON member.email = @patrick_email
            WHERE owner.email = @email AND p.title = 'test project'
            ON CONFLICT (project_id, user_id) DO NOTHING;
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue("email", email);
            command.Parameters.AddWithValue("password_hash", passwordHash);
            command.Parameters.AddWithValue("patrick_email", patrickEmail);
            command.Parameters.AddWithValue("patrick_password_hash", patrickPasswordHash);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var users = new List<(Guid Id, string Email, string Name)>();
        var firstNames = new[] { "Alex", "Jordan", "Taylor", "Morgan", "Riley", "Casey", "Avery", "Jamie", "Cameron", "Drew" };
        var middleNames = new[] { "Bob", "Lee", "Quinn", "Robin", "Sam", "Blake", "Kim", "Elliot" };
        var lastNames = new[] { "Doe", "Smith", "Johnson", "Brown", "Wilson", "Taylor", "Clark", "Martin" };

        for (var index = 1; index <= 8; index++)
        {
            var userEmail = $"test{index}@test.com";
            var name = $"{firstNames[Random.Shared.Next(firstNames.Length)]} ";
            var middleNameCount = Random.Shared.Next(0, 3);
            for (var middleIndex = 0; middleIndex < middleNameCount; middleIndex++)
            {
                name += $"{middleNames[Random.Shared.Next(middleNames.Length)]} ";
            }
            name += lastNames[Random.Shared.Next(lastNames.Length)];

            var userPasswordHash = passwordHasher.HashPassword(userEmail, "1234");
            await using var userCommand = new NpgsqlCommand(
                """
                INSERT INTO users (email, password, name)
                VALUES (@email, @password, @name)
                ON CONFLICT (email) DO UPDATE SET password = EXCLUDED.password
                RETURNING id, email, name;
                """,
                connection,
                transaction);
            userCommand.Parameters.AddWithValue("email", userEmail);
            userCommand.Parameters.AddWithValue("password", userPasswordHash);
            userCommand.Parameters.AddWithValue("name", name);
            await using var reader = await userCommand.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            users.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
        }

        var labels = new[] { "Bug", "Design", "Urgent", "Backend", "Frontend", "Research", "Release", "Testing", "Support" };
        var priorities = new[] { "critical", "high", "medium", "low" };
        var cardTypes = new[] { "epic", "feature", "story", "bug", "task" };
        var commentTexts = new[] { "Looks good", "Needs a review", "Updated this card", "Ready to test", "Follow up soon" };
        var extraColumnNames = new[] { "review", "testing", "blocked" };

        for (var projectNumber = 1; projectNumber <= 5; projectNumber++)
        {
            var owner = users[Random.Shared.Next(users.Count)];
            await using var projectCommand = new NpgsqlCommand(
                """
                INSERT INTO projects (title, owner_id, description)
                SELECT @title, @owner_id, @description
                WHERE NOT EXISTS (SELECT 1 FROM projects WHERE title = @title)
                RETURNING id;
                """,
                connection,
                transaction);
            projectCommand.Parameters.AddWithValue("title", $"Additional Test Project {projectNumber}");
            projectCommand.Parameters.AddWithValue("owner_id", owner.Id);
            projectCommand.Parameters.AddWithValue("description", $"Seeded project {projectNumber}");
            var projectResult = await projectCommand.ExecuteScalarAsync(cancellationToken);
            if (projectResult is not Guid projectId)
            {
                continue;
            }

            var columnNames = new List<string> { "backlog", "to-do", "inprogress", "done" };
            if (projectNumber % 2 == 0)
            {
                var extraColumnCount = Random.Shared.Next(1, extraColumnNames.Length + 1);
                columnNames.AddRange(extraColumnNames.OrderBy(_ => Random.Shared.Next()).Take(extraColumnCount));
            }

            var columnIds = new List<Guid>();
            for (var position = 0; position < columnNames.Count; position++)
            {
                await using var columnCommand = new NpgsqlCommand(
                    """
                    INSERT INTO board_columns (project_id, title, position)
                    VALUES (@project_id, @title, @position)
                    RETURNING id;
                    """,
                    connection,
                    transaction);
                columnCommand.Parameters.AddWithValue("project_id", projectId);
                columnCommand.Parameters.AddWithValue("title", columnNames[position]);
                columnCommand.Parameters.AddWithValue("position", position);
                columnIds.Add((Guid)(await columnCommand.ExecuteScalarAsync(cancellationToken))!);
            }

            var projectLabels = new List<Guid>();
            var labelCount = Random.Shared.Next(2, 9);
            var selectedLabelNames = labels.OrderBy(_ => Random.Shared.Next()).Take(labelCount);
            foreach (var labelName in selectedLabelNames)
            {
                await using var labelCommand = new NpgsqlCommand(
                    """
                    INSERT INTO labels (project_id, color, worktype)
                    VALUES (@project_id, @color, @worktype)
                    RETURNING id;
                    """,
                    connection,
                    transaction);
                labelCommand.Parameters.AddWithValue("project_id", projectId);
                labelCommand.Parameters.AddWithValue("color", $"#{Random.Shared.Next(0x1000000):X6}");
                labelCommand.Parameters.AddWithValue("worktype", labelName);
                projectLabels.Add((Guid)(await labelCommand.ExecuteScalarAsync(cancellationToken))!);
            }

            var cardIds = new Dictionary<string, Guid>();
            foreach (var cardType in cardTypes)
            {
                await using var cardCommand = new NpgsqlCommand(
                    """
                    INSERT INTO cards (column_id, title, card_type, priority)
                    VALUES (@column_id, @title, @card_type::card_type, @priority::card_priority)
                    RETURNING id;
                    """,
                    connection,
                    transaction);
                cardCommand.Parameters.AddWithValue("column_id", columnIds[Random.Shared.Next(columnIds.Count)]);
                cardCommand.Parameters.AddWithValue("title", $"{cardType} {projectNumber}");
                cardCommand.Parameters.AddWithValue("card_type", cardType);
                cardCommand.Parameters.AddWithValue("priority", priorities[Random.Shared.Next(priorities.Length)]);
                cardIds.Add(cardType, (Guid)(await cardCommand.ExecuteScalarAsync(cancellationToken))!);
            }

            var cardRelationships = new[]
            {
                ("epic", "feature"),
                ("feature", "story"),
                ("feature", "bug"),
                ("story", "task")
            };
            foreach (var (parentType, childType) in cardRelationships)
            {
                await using var childCommand = new NpgsqlCommand(
                    """
                    INSERT INTO card_children (card_parent_id, parent_type, card_child_id, child_type)
                    VALUES (@parent_id, @parent_type::card_type, @child_id, @child_type::card_type);
                    """,
                    connection,
                    transaction);
                childCommand.Parameters.AddWithValue("parent_id", cardIds[parentType]);
                childCommand.Parameters.AddWithValue("parent_type", parentType);
                childCommand.Parameters.AddWithValue("child_id", cardIds[childType]);
                childCommand.Parameters.AddWithValue("child_type", childType);
                await childCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            foreach (var cardId in cardIds.Values.Where(_ => Random.Shared.Next(2) == 0))
            {
                await using var cardLabelCommand = new NpgsqlCommand(
                    """
                    INSERT INTO card_labels (card_id, label_id)
                    VALUES (@card_id, @label_id);
                    """,
                    connection,
                    transaction);
                cardLabelCommand.Parameters.AddWithValue("card_id", cardId);
                cardLabelCommand.Parameters.AddWithValue("label_id", projectLabels[Random.Shared.Next(projectLabels.Count)]);
                await cardLabelCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            var projectMembers = users.Where(user => user.Id != owner.Id)
                .OrderBy(_ => Random.Shared.Next())
                .Take(Random.Shared.Next(1, 4))
                .ToList();
            foreach (var member in projectMembers)
            {
                await using var memberCommand = new NpgsqlCommand(
                    """
                    INSERT INTO project_members (project_id, user_id, user_name, role)
                    VALUES (@project_id, @user_id, @user_name, @role::project_role);
                    """,
                    connection,
                    transaction);
                memberCommand.Parameters.AddWithValue("project_id", projectId);
                memberCommand.Parameters.AddWithValue("user_id", member.Id);
                memberCommand.Parameters.AddWithValue("user_name", member.Name);
                memberCommand.Parameters.AddWithValue("role", Random.Shared.Next(2) == 0 ? "admin" : "user");
                await memberCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            var commentCount = Random.Shared.Next(1, 5);
            for (var commentIndex = 0; commentIndex < commentCount; commentIndex++)
            {
                var commenter = users[Random.Shared.Next(users.Count)];
                await using var commentCommand = new NpgsqlCommand(
                    """
                    INSERT INTO comments (card_id, text, user_id)
                    VALUES (@card_id, @text, @user_id);
                    """,
                    connection,
                    transaction);
                commentCommand.Parameters.AddWithValue("card_id", cardIds[cardTypes[Random.Shared.Next(cardTypes.Length)]]);
                commentCommand.Parameters.AddWithValue("text", commentTexts[Random.Shared.Next(commentTexts.Length)]);
                commentCommand.Parameters.AddWithValue("user_id", commenter.Id);
                await commentCommand.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }


    static string GenerateDataSeed(string csvPath, string sqlPath)
    {
        var lines = File.ReadAllLines(csvPath);

        if (lines.Length < 2)
            throw new InvalidOperationException("CSV must contain at least two rows.");

        string[] columnNames = lines[0].Split(';');
        string[] columnTypes = lines[1].Split(';');

        if (columnNames.Length != columnTypes.Length)
            throw new InvalidOperationException(
                "The number of column names does not match the number of column types.");

        var sql = new StringBuilder();

        var dataRows = lines
            .Skip(2)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        if (dataRows.Count == 0)
            throw new InvalidOperationException("CSV contains no data rows.");

        // Generate the INSERT column list dynamically.
        sql.AppendLine();
        sql.AppendLine("INSERT INTO cereals (");
        sql.AppendLine($"    {string.Join(", ", columnNames)}");
        sql.AppendLine(")");
        sql.AppendLine("VALUES");

        for (int i = 0; i < dataRows.Count; i++)
        {
            string[] values = dataRows[i].Split(';');

            if (values.Length != columnNames.Length)
            {
                throw new InvalidOperationException(
                    $"Invalid number of columns on CSV line {i + 3}.");
            }

            var formattedValues = new List<string>();

            for (int j = 0; j < values.Length; j++)
            {
                string value = values[j].Trim();
                string type = columnTypes[j].Trim();

                string formattedValue = type.ToLowerInvariant() switch
                {
                    "string" => $"'{EscapeSqlString(value)}'",
                    "categorical" => $"'{EscapeSqlString(value)}'",
                    "int" => int.Parse(
                        value, CultureInfo.InvariantCulture)
                        .ToString(CultureInfo.InvariantCulture),
                    "float" => double.Parse(
                        value, CultureInfo.InvariantCulture)
                        .ToString(CultureInfo.InvariantCulture),

                    _ => throw new InvalidOperationException(
                        $"Unsupported column type: {type}")
                };

                formattedValues.Add(formattedValue);
            }

            sql.Append($"    ({string.Join(", ", formattedValues)})");

            if (i < dataRows.Count - 1)
                sql.AppendLine(",");
            else
                sql.AppendLine(";");
        }

        File.WriteAllText(sqlPath, sql.ToString());

        return sql.ToString();
    }


    //static string GenerateDataSeed(string csvPath, string sqlPath)
    //{
    //    File.Delete(sqlPath);
    //    var lines = File.ReadAllLines(csvPath);

    //    var sql = new StringBuilder();

    //    sql.AppendLine();
    //    sql.AppendLine(
    //            """
    //            INSERT INTO cereals (
    //                name, mfr, type, calories, protein, fat, sodium,
    //                fiber, carbo, sugars, potass, vitamins, shelf,
    //                weight, cups, rating
    //            )
    //            VALUES
    //            """);

    //    var dataRows = lines.Skip(2).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();

    //    for (int i = 0; i < dataRows.Count; i++)
    //    {
    //        var columns = dataRows[i].Split(';');

    //        if (columns.Length != 16)
    //        {
    //            throw new InvalidOperationException(
    //                $"Invalid number of columns on CSV line {i + 3}.");
    //        }

    //        string name = EscapeSqlString(columns[0]);
    //        string mfr = EscapeSqlString(columns[1]);
    //        string type = EscapeSqlString(columns[2]);

    //        int calories = int.Parse(columns[3], CultureInfo.InvariantCulture);
    //        int protein = int.Parse(columns[4], CultureInfo.InvariantCulture);
    //        int fat = int.Parse(columns[5], CultureInfo.InvariantCulture);
    //        int sodium = int.Parse(columns[6], CultureInfo.InvariantCulture);

    //        double fiber = double.Parse(columns[7], CultureInfo.InvariantCulture);
    //        double carbo = double.Parse(columns[8], CultureInfo.InvariantCulture);

    //        int sugars = int.Parse(columns[9], CultureInfo.InvariantCulture);
    //        int potass = int.Parse(columns[10], CultureInfo.InvariantCulture);
    //        int vitamins = int.Parse(columns[11], CultureInfo.InvariantCulture);
    //        int shelf = int.Parse(columns[12], CultureInfo.InvariantCulture);

    //        double weight = double.Parse(columns[13], CultureInfo.InvariantCulture);
    //        double cups = double.Parse(columns[14], CultureInfo.InvariantCulture);
    //        double rating = double.Parse(columns[15], CultureInfo.InvariantCulture);

    //        string values =
    //            $"('{name}', '{mfr}', '{type}', " +
    //            $"{calories}, {protein}, {fat}, {sodium}, " +
    //            $"{fiber.ToString(CultureInfo.InvariantCulture)}, " +
    //            $"{carbo.ToString(CultureInfo.InvariantCulture)}, " +
    //            $"{sugars}, {potass}, {vitamins}, {shelf}, " +
    //            $"{weight.ToString(CultureInfo.InvariantCulture)}, " +
    //            $"{cups.ToString(CultureInfo.InvariantCulture)}, " +
    //            $"{rating.ToString(CultureInfo.InvariantCulture)})";

    //        sql.Append(values);

    //        if (i < dataRows.Count - 1)
    //        {
    //            sql.AppendLine(",");
    //        }
    //        else
    //        {
    //            sql.AppendLine(";");
    //        }
    //    }

    //    return sql.ToString();
    //}

    static string EscapeSqlString(string value)
    {
        return value.Replace("'", "''");
    }
}