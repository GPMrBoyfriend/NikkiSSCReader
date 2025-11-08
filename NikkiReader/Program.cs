using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Collections; // Add this for DictionaryEntry
using System.Collections.Generic; // Add this for Dictionary
using System.Collections.Specialized; // Add this for OrderedDictionary
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using System.IO;
using System.Threading.Tasks;

const string ApplicationName = "NikkiAutoSheet";
const string SpreadsheetId = "";
const string SheetName = "";

Dictionary<(int R, int G, int B), string> ownerByColor = new Dictionary<(int R, int G, int B), string>
{
    { (213, 79, 93), "Gilded Past" },
    { (132, 86, 171), "Peppergem" },
    { (91, 143, 41), "Wild Hearts" },
    { (133, 93, 57), "" },
};

// OrderedDictionary where keys are strings and values are Points
OrderedDictionary locations = new OrderedDictionary
{
    { "Fortune falls", new Point(1778, 189) },
    { "Dreamwoven ruins", new Point(1809, 258) },
    { "Great wish tree square", new Point(1808, 327) },
    { "Lakeside district", new Point(1807, 428) },
    { "Outskirts forest", new Point(1808, 500) },

    { "Sacred mountains", new Point(1849, 706) },
    { "Fallen wish highlands", new Point(1806, 737) },
    { "Grand tree valley", new Point(1778, 918) },
    { "Brookwood forest", new Point(1637, 918) },

    { "Border outpost", new Point(1468, 926) },
    { "Palace ruins", new Point(1278, 898) },
    { "Meadow wharf", new Point(1182, 924) },
    { "Breezy meadow activity area", new Point(1041, 925) },
    { "Bug song hills", new Point(1037, 643) },
    { "Sleepy fish hills", new Point(1038, 498) },

    { "Stoneville market", new Point(1040, 401) },
    { "Flower fields residence", new Point(1040, 261) },
    { "Dye workshop", new Point(1063, 324) },
    { "Rockfall valley", new Point(1204, 396) },

    { "Stellar fishing ground", new Point(1123, 184) },
    { "Ripple estate", new Point(1220, 176) },
    { "Windrider mill", new Point(1362, 173) },
    { "Market of mirth", new Point(1501, 172) },
    { "Golden Fields", new Point(1648, 176) }, 
    { "Stonecrown", new Point(1287, 377) }, 
    { "Prosperville", new Point(1428, 373) }, 
    { "Choo-Choo station", new Point(1501, 302) }, 
    };

Console.WriteLine("Press ESC to stop.");
while (!(Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Escape))
{
    Point mouse;
    MouseHelper.GetCursorPos(out mouse);
    Console.WriteLine($"Mouse at: {mouse.X}, {mouse.Y}");
    Console.WriteLine($"Color at mouse: {GetColorAt(mouse.X, mouse.Y)}");

    Console.WriteLine("Updating onwership...");
    
    OrderedDictionary<string, string> locationOwners = new OrderedDictionary<string, string>();
    foreach (DictionaryEntry entry in locations)
    {
        string locationName = (string)entry.Key;
        Point locationPoint = (Point)entry.Value;
        System.Drawing.Color locationColor = GetColorAt(locationPoint.X, locationPoint.Y);
        if (ownerByColor.TryGetValue((locationColor.R, locationColor.G, locationColor.B), out var owner))
        {
            locationOwners[locationName] = owner;
        }
        else {
               Console.WriteLine($"Location '{locationName}' has unknown color {locationColor}");       
        }
    }

    foreach (var kvp in locationOwners)
    {
        Console.WriteLine($"Location '{kvp.Key}' has owner {kvp.Value}");
    }

    try {
        AddLocationColorsToGoogleSheet(locationOwners).Wait();
    }
    catch (Exception ex) {
        Console.WriteLine($"Error updating Google Sheet: {ex.Message}");
    }
    
    Thread.Sleep(5000); // Poll every 5 seconds
}

static System.Drawing.Color GetColorAt(int x, int y)
{
    Bitmap bmp = new Bitmap(1, 1);
    Rectangle bounds = new Rectangle(x, y, 1, 1);
    using (Graphics g = Graphics.FromImage(bmp))
        g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
    return bmp.GetPixel(0, 0);
}

static async Task AddLocationColorsToGoogleSheet(OrderedDictionary<string, string> locationColors)
{
    if (locationColors.Count == 0) {
        Console.WriteLine("No location colors to update.");
        return;
    }

    // Path to your service account credentials JSON file
    string[] Scopes = { SheetsService.Scope.Spreadsheets };

    GoogleCredential credential;
    using (var stream = new FileStream("credentials.json", FileMode.Open, FileAccess.Read))
    {
        credential = GoogleCredential.FromStream(stream).CreateScoped(Scopes);
    }

    var service = new SheetsService(new BaseClientService.Initializer()
    {
        HttpClientInitializer = credential,
        ApplicationName = ApplicationName,
    });

    var values = new List<IList<object>>();
    foreach (var kvp in locationColors)
    {
        values.Add(new List<object> { kvp.Key, kvp.Value });
    }

    var valueRange = new ValueRange
    {
        Values = values
    };

    var updateRequest = service.Spreadsheets.Values.Update(valueRange, SpreadsheetId, $"{SheetName}!A1");
    updateRequest.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
    await updateRequest.ExecuteAsync();
}

// Helper to get mouse position
public static class MouseHelper
{
    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out Point lpPoint);
}
