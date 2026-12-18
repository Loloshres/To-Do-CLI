using System.Text.Json;
using System.IO;

TaskManager mg = new TaskManager();
try
{
    mg.LoadJSON();
}
catch (InvalidDataException exception)
{
    Console.Error.WriteLine($"Ошибка в сохранённых задачах: {exception.Message}");
    return;
}
catch (IOException exception)
{
    Console.Error.WriteLine($"Не удалось прочитать или сохранить задачи: {exception.Message}");
    return;
}
catch (UnauthorizedAccessException exception)
{
    Console.Error.WriteLine($"Нет доступа к файлу задач: {exception.Message}");
    return;
}

ToDo toDo = new ToDo();

toDo.Interaction(mg);


class ToDo
{
    public void Interaction(TaskManager manager)
    {
        while (true)
        {
            PrintMenu();
            IntegerInputResult commandResult = ReadInteger("Введите номер команды:", out int methodNum);
            if (commandResult == IntegerInputResult.EndOfInput)
            {
                return;
            }

            if (commandResult == IntegerInputResult.Invalid)
            {
                Console.WriteLine("Введите номер команды целым числом.");
                continue;
            }

            switch (methodNum)
            {
                case 0:
                    Console.WriteLine("Программа завершила работу!");
                    return;

                case 1:
                    Console.WriteLine("Введите вашу задачу:");
                    string? nameOfTask = Console.ReadLine();
                    if (nameOfTask is null)
                    {
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(nameOfTask))
                    {
                        Console.WriteLine("Текст задачи не может быть пустым.");
                        break;
                    }

                    manager.AddTask(nameOfTask);
                    Console.WriteLine("Задача добавлена");
                    break;

                case 2:
                    IntegerInputResult removeResult = ReadInteger(
                        "Введите Id задачи, которую хотите удалить:",
                        out int removeId);
                    if (removeResult == IntegerInputResult.EndOfInput)
                    {
                        return;
                    }

                    if (removeResult == IntegerInputResult.Invalid)
                    {
                        Console.WriteLine("Id должен быть целым числом.");
                        break;
                    }

                    if (manager.RemoveTask(removeId))
                    {
                        Console.WriteLine($"Задача под номером {removeId} убрана");
                    }
                    else
                    {
                        Console.WriteLine($"Задача с Id {removeId} не найдена.");
                    }
                    break;

                case 3:
                    if (manager.Tasks.Count == 0)
                    {
                        Console.WriteLine("Список задач пуст.");
                        break;
                    }

                    foreach (TaskItem task in manager.Tasks)
                    {
                        Console.WriteLine($"{task.Id}. {task.Name} | Статус: {task.IsCompleted}");
                    }
                    break;

                case 4:
                    IntegerInputResult completeResult = ReadInteger(
                        "Введите Id задачи, которую нужно выполнить:",
                        out int completeId);
                    if (completeResult == IntegerInputResult.EndOfInput)
                    {
                        return;
                    }

                    if (completeResult == IntegerInputResult.Invalid)
                    {
                        Console.WriteLine("Id должен быть целым числом.");
                        break;
                    }

                    switch (manager.SetComplete(completeId))
                    {
                        case TaskManager.CompletionResult.Completed:
                            Console.WriteLine("Задача выполнена");
                            break;
                        case TaskManager.CompletionResult.AlreadyCompleted:
                            Console.WriteLine("Задача уже выполнена.");
                            break;
                        default:
                            Console.WriteLine($"Задача с Id {completeId} не найдена.");
                            break;
                    }
                    break;

                default:
                    Console.WriteLine("Неверная команда! Попробуйте ещё раз.");
                    break;
            }

            Console.WriteLine("Нажмите ENTER.");
            if (Console.ReadLine() is null)
            {
                return;
            }

            Console.WriteLine("---------------------------------------");
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine("1. Добавить задачу");
        Console.WriteLine("2. Удалить задачу");
        Console.WriteLine("3. Показать задачи");
        Console.WriteLine("4. Выполнить задачу");
        Console.WriteLine("0. Выход");
        Console.WriteLine("---------------------------------------");
    }

    private static IntegerInputResult ReadInteger(string prompt, out int value)
    {
        Console.WriteLine(prompt);
        string? input = Console.ReadLine();
        if (input is null)
        {
            value = default;
            return IntegerInputResult.EndOfInput;
        }

        return int.TryParse(input, out value)
            ? IntegerInputResult.Valid
            : IntegerInputResult.Invalid;
    }

    private enum IntegerInputResult
    {
        Valid,
        Invalid,
        EndOfInput
    }
}


public class TaskItem
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool IsCompleted { get; set; }

    public TaskItem(int id, string name) {Id = id; Name = name;}

    public void MarkAsCompleted()
    {
        IsCompleted = true;
    }
}


public class TaskManager
{
    private static readonly string _dataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ToDoCLI");
    private static readonly string _dataFilePath = Path.Combine(_dataDirectory, "task.json");
    private static readonly string[] _legacyDataFilePaths =
    {
        Path.Combine(Environment.CurrentDirectory, "task.json"),
        Path.Combine(AppContext.BaseDirectory, "task.json")
    };

    public List<TaskItem> Tasks { get; private set; } = new List<TaskItem>();
    private long _nextId = 1;

    public enum CompletionResult
    {
        NotFound,
        AlreadyCompleted,
        Completed
    }

    public void AddTask(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Текст задачи не может быть пустым.", nameof(name));
        }

        if (_nextId > int.MaxValue)
        {
            throw new InvalidOperationException("Достигнуто максимальное количество задач.");
        }

        Tasks.Add(new TaskItem((int)_nextId, name));
        _nextId++;
        SaveToJSON();
    }

    public bool RemoveTask(int id)
    {
        if (Tasks.RemoveAll(task => task.Id == id) == 0)
        {
            return false;
        }

        SaveToJSON();
        return true;
    }

    public CompletionResult SetComplete(int id)
    {
        TaskItem? task = Tasks.FirstOrDefault(task => task.Id == id);
        if (task is null)
        {
            return CompletionResult.NotFound;
        }

        if (task.IsCompleted)
        {
            return CompletionResult.AlreadyCompleted;
        }

        task.MarkAsCompleted();
        SaveToJSON();
        return CompletionResult.Completed;
    }

    public void SaveToJSON()
    {
        string json = JsonSerializer.Serialize(Tasks);
        WriteAtomically(json);
    }

    private static void WriteAtomically(string content)
    {
        Directory.CreateDirectory(_dataDirectory);
        string temporaryFilePath = Path.Combine(_dataDirectory, $"task.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryFilePath, content);
            File.Move(temporaryFilePath, _dataFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }

    public void LoadJSON()
    {
        string? json = ReadTextIfExists(_dataFilePath);
        string sourceFilePath = _dataFilePath;

        if (json is null)
        {
            string dataFilePath = Path.GetFullPath(_dataFilePath);
            foreach (string legacyDataFilePath in _legacyDataFilePaths)
            {
                if (PathsAreEqual(legacyDataFilePath, dataFilePath))
                {
                    continue;
                }

                json = ReadTextIfExists(legacyDataFilePath);
                if (json is null)
                {
                    continue;
                }

                sourceFilePath = legacyDataFilePath;
                break;
            }
        }

        if (json is null)
        {
            return;
        }

        List<TaskItem>? loadedTasks;
        try
        {
            loadedTasks = JsonSerializer.Deserialize<List<TaskItem>>(json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Файл '{sourceFilePath}' содержит некорректный JSON.",
                exception);
        }

        if (loadedTasks is null)
        {
            throw new InvalidDataException($"Файл '{sourceFilePath}' не содержит списка задач.");
        }

        ValidateTasks(loadedTasks, sourceFilePath);

        if (!PathsAreEqual(sourceFilePath, _dataFilePath))
        {
            WriteAtomically(json);
            File.Delete(sourceFilePath);
        }

        Tasks = loadedTasks;
        _nextId = loadedTasks.Count == 0 ? 1 : (long)loadedTasks.Max(task => task.Id) + 1;
    }

    private static bool PathsAreEqual(string firstPath, string secondPath)
    {
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return string.Equals(Path.GetFullPath(firstPath), Path.GetFullPath(secondPath), comparison);
    }

    private static string? ReadTextIfExists(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (IOException exception)
        {
            throw new IOException($"Не удалось прочитать файл '{path}'.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException($"Нет доступа к файлу '{path}'.", exception);
        }
    }

    private static void ValidateTasks(List<TaskItem> tasks, string sourceFilePath)
    {
        HashSet<int> ids = new();
        foreach (TaskItem? task in tasks)
        {
            if (task is null ||
                task.Id <= 0 ||
                task.Name is null ||
                !ids.Add(task.Id))
            {
                throw new InvalidDataException(
                    $"Файл '{sourceFilePath}' содержит задачу с некорректными или повторяющимися данными.");
            }
        }
    }
}

