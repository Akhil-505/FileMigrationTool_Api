using Serilog;                     
using System;                       
using System.IO;                   
using System.Net.Http.Json;        
using System.Text.Json;             
using System.Threading.Tasks;

// Holds all configurable application settings loaded from appsettings.json
class AppSettings
{
    public string SourcePath { get; set; } = "";        // Home path
    public string RProfilesPath { get; set; } = "";     // RProfiles path
    public string DestinationPath { get; set; } = "";   // Folder_Redirects

    public string UserHomeFolderName { get; set; } = "Home";
    public string UserApiBaseUrl { get; set; } = "";
    public string UserApiEndpoint { get; set; } = "";
    public int MaxRetries { get; set; } = 3;
}

// Represents a User returned from the User Web API
class User
{
    public string Name { get; set; } = "";   
    public string Email { get; set; } = "";  
}

static class RetryHelper
{
    // Executes an action with retry logic and structured logging
    public static void Execute(Action action, string operation,int MaxRetries)
    {
        int attempt = 0;

        while (true)
        {
            try
            {
                attempt++;
                action();   
                return;
            }
            catch (Exception ex)
            {
                if (attempt >= MaxRetries)
                {
                    Log.Error(ex,
                        "Operation '{Operation}' failed after {Attempts} attempts",
                        operation, attempt);
                    return;
                }

                Log.Warning(ex,
                    "Operation '{Operation}' failed on attempt {Attempt}. Retrying...",
                    operation, attempt);
            }
        }
    }
}

class Program
{
    // Calls the User Web API to retrieve user details based on key
    static async Task<User?> GetUserFromApiAsync(string key, AppSettings settings)
    {
        try
        {
            string endpoint = settings.UserApiEndpoint.Replace("{key}", key);  
            string url = $"{settings.UserApiBaseUrl}{endpoint}";               


            using var client = new HttpClient();                               
            var response = await client.GetAsync(url);                         

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning("User API returned status {Status} for key {Key}",
                            response.StatusCode, key);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<User>();          
        }
        catch (Exception ex)
        {
            Log.Error(ex.Message, "Error calling User API for key {Key}", key);
            return null;
        }
    }

    // Application entry point with async support
    static async Task Main(string[] args)
    {
        ConfigureLogging();
        Log.Information("---Migration Started---");

        var settings = LoadSettings("appsettings.json");
        if (settings == null)
        {
            Log.Fatal("Unable to load appsettings.json. Application exiting.");
            return;
        }
        Directory.CreateDirectory(settings.DestinationPath);
        var homeDirectories = Directory.GetDirectories(settings.SourcePath);
        Log.Information("Found {Count} folders in Home.", homeDirectories.Length);

        foreach (var homeDir in homeDirectories)
        {
            var folderName = Path.GetFileName(homeDir);
            if (string.IsNullOrEmpty(folderName))
                continue;

            string key = folderName;
            Log.Information("Processing Home folder: {Folder} -> key {Key}", folderName, key);

            // Fetch user from API
            User? user = await GetUserFromApiAsync(key, settings);
            if (user == null)
            {
                Log.Warning("No user found for key {Key}. Skipping.", key);
                continue;
            }

            string destUserFolderName = GetLocalPartOfEmail(user.Email);
            if (string.IsNullOrEmpty(destUserFolderName))
            {
                Log.Warning("Invalid email {Email}. Skipping.", user.Email);
                continue;
            }

            // Destination user root
            string destUserRoot =
                Path.Combine(settings.DestinationPath, destUserFolderName);

            //Migrate HOME → Destination\User\Home
            
            string destHomePath =
                Path.Combine(destUserRoot, settings.UserHomeFolderName);

            RetryHelper.Execute(
                () => Directory.CreateDirectory(destHomePath),
                $"CreateDirectory:{destHomePath}",
                settings.MaxRetries
            );

            RetryHelper.Execute(
                () => CopyDirectory(homeDir, destHomePath),
                $"CopyDirectory:Home:{homeDir}",
                settings.MaxRetries
            );

            
            // Migrate RProfiles → Destination\User (if exists)
            
            string rProfileFolderName = $"{folderName}.V2";
            string rProfileSourcePath =
                Path.Combine(settings.RProfilesPath, rProfileFolderName);

            if (Directory.Exists(rProfileSourcePath))
            {
                RetryHelper.Execute(
                    () => Directory.CreateDirectory(destUserRoot),
                    $"CreateDirectory:{destUserRoot}",
                    settings.MaxRetries
                );

                RetryHelper.Execute(
                    () => CopyDirectory(rProfileSourcePath, destUserRoot),
                    $"CopyDirectory:RProfiles:{rProfileSourcePath}",
                    settings.MaxRetries
                );
            }
            else
            {
                Log.Information("RProfiles not found for user {User}. Skipping RProfiles migration.",
                                destUserFolderName);
            }
        }


        Log.Information("Migration completed successfully.");
        Log.CloseAndFlush();
    }


    // Configures Serilog
    static void ConfigureLogging()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                path: "logs/migration-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();
    }

    // Reads and deserializes application configuration file
    static AppSettings? LoadSettings(string fileName)
    {
        try
        {
            var json = File.ReadAllText(fileName);
            return JsonSerializer.Deserialize<AppSettings>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch
        {
            return null;
        }
    }

    // Trims a fixed number of characters from the end of folder name
    //static string TrimKey(string folderName, int discardLength)
    //{
    //    if (discardLength <= 0) return folderName;
    //    if (folderName.Length <= discardLength) return folderName;
    //    return folderName.Substring(0, folderName.Length - discardLength);
    //}

    // Extracts local-part (before @) from email address
    static string GetLocalPartOfEmail(string email)
    {
        int atIndex = email.IndexOf('@');
        if (atIndex <= 0) return string.Empty;
        return email.Substring(0, atIndex);
    }

    //copies files and folders from source to destination
    static void CopyDirectory(string sourceDir, string destDir)
    {
        foreach (string file in Directory.GetFiles(sourceDir))           // Copy files
        {
            string fileName = Path.GetFileName(file);
            string destFile = Path.Combine(destDir, fileName);
            File.Copy(file, destFile, overwrite: true);
        }

        foreach (string directory in Directory.GetDirectories(sourceDir)) // Copy subdirectories
        {
            string dirName = Path.GetFileName(directory);
            string destSubDir = Path.Combine(destDir, dirName);
            Directory.CreateDirectory(destSubDir);
            CopyDirectory(directory, destSubDir);
        }
        Log.Information($"Successfully Copied from {sourceDir} to {destDir}");
       
    }
}
