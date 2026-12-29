namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Fixtures;

/// <summary>Real Quickbase responses from the Suppliers table (bqrcgnatz), trimmed.</summary>
public static class SupplierResponses
{
    /// <summary>The detail query for record 17511.</summary>
    public const string FirstClassAutoSalvage = """
        {
          "data": [
            {
              "3": { "value": 17511 },
              "8": { "value": "1st Class Auto Salvage" },
              "9": { "value": "2350 Vulcan Rd" },
              "10": { "value": "Apopka" },
              "11": { "value": "FL" },
              "12": { "value": "32703" },
              "28": { "value": 67 },
              "64": { "value": "United States" },
              "74": { "value": { "email": "john@scrapgo.com", "id": "67648474.dyx6", "name": "john@scrapgo.com" } },
              "116": { "value": null },
              "123": { "value": [ "David Esteves " ] },
              "129": { "value": 2 },
              "133": { "value": "" },
              "214": { "value": 2 },
              "301": { "value": "pipoe720@hotmail.com" },
              "320": { "value": "Net 5" },
              "321": { "value": true },
              "346": { "value": 257 },
              "355": { "value": "(321) 356-4622" },
              "1": { "value": "2024-03-04T15:20:00Z" },
              "4": { "value": { "email": "dale@scrapgo.com", "id": "11111111.aaaa", "name": "Dale" } },
              "18": { "value": 28.6934 },
              "63": { "value": "Auto Salvage" },
              "65": { "value": true },
              "84": { "value": "Contacted" },
              "91": { "value": 3 },
              "101": { "value": 41 },
              "118": { "value": 18234.56 },
              "122": { "value": [ "pipoe720@hotmail.com" ] },
              "141": { "value": "2026-11-02" },
              "191": { "value": "Shipping" },
              "193": { "value": "Connected" },
              "212": { "value": "2026-10-06T18:30:00Z" },
              "224": { "value": false },
              "295": { "value": "2350 Vulcan Rd" },
              "298": { "value": "FL" },
              "313": { "value": "2025-01-15" },
              "325": { "value": "No" },
              "336": { "value": 180 },
              "353": { "value": 12.5 },
              "372": { "value": 10450.25 },
              "388": { "value": "Yes" },
              "402": { "value": [ "Shred", "Cast" ] }
            }
          ],
          "fields": [],
          "metadata": { "numFields": 44, "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>A record with Dead Freight (321) unchecked, i.e. Exempt.</summary>
    public const string DeadFreightUnchecked = """
        {
          "data": [ { "3": { "value": 9583 }, "8": { "value": "1st Class Auto Salvage" }, "321": { "value": false } } ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>A record whose payment terms aren't one of the known values.</summary>
    public const string UnknownPaymentTerms = """
        {
          "data": [ { "3": { "value": 9583 }, "8": { "value": "1st Class Auto Salvage" }, "320": { "value": "Net 15" } } ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>The call and prospect status query for record 17511 (sample values).</summary>
    public const string CallProspectStatus = """
        {
          "data": [
            {
              "3": { "value": 17511 },
              "97": { "value": "Spoke to David; call back next week." },
              "181": { "value": "2026-10-15" },
              "192": { "value": "Prospect" },
              "193": { "value": "No Answer - Voice Mail" },
              "197": { "value": "Yes" },
              "236": { "value": "Payment Terms" },
              "238": { "value": "Wants Net 5 instead of Net 10." }
            }
          ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>A call and prospect status with dropdown text that isn't a known value, and empty fields.</summary>
    public const string CallProspectStatusUnknownChoices = """
        {
          "data": [ { "3": { "value": 9583 }, "181": { "value": "" }, "193": { "value": "Left a message" }, "236": { "value": "Too expensive" } } ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>The yard capabilities query for record 17511 (sample values; every field a checkbox).</summary>
    public const string YardCapabilities = """
        {
          "data": [
            {
              "3": { "value": 17511 },
              "65": { "value": true },
              "78": { "value": true },
              "182": { "value": false },
              "183": { "value": false },
              "184": { "value": true },
              "185": { "value": false },
              "186": { "value": true },
              "187": { "value": false },
              "204": { "value": false },
              "205": { "value": true },
              "225": { "value": false },
              "230": { "value": false },
              "359": { "value": true }
            }
          ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>The Target Pricing — Progress Rail query for record 17511 (sample values; some empty).</summary>
    public const string TargetPricingProgressRail = """
        {
          "data": [
            {
              "3": { "value": 17511 },
              "8": { "value": "PYP - Hawkins Point 1207" },
              "336": { "value": 180 },
              "337": { "value": "Net Ton" },
              "339": { "value": 2.5 },
              "340": { "value": 22 },
              "341": { "value": 1100.5 },
              "342": { "value": 205.75 },
              "345": { "value": 257 },
              "346": { "value": 257 },
              "347": { "value": 0.1285 },
              "348": { "value": 12.85 },
              "349": { "value": 287.84 },
              "343": { "value": 812 },
              "344": { "value": "MetalX - Delta" },
              "351": { "value": 50.02 },
              "352": { "value": "#1 HMS" },
              "353": { "value": 25.75 },
              "358": { "value": "" },
              "363": { "value": -5 }
            }
          ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>The in-stock items of supplier 17511 (sample values): two items, the second with unknown dropdown text.</summary>
    public const string InStockItems = """
        {
          "data": [
            {
              "3": { "value": 501 },
              "6": { "value": "Aluminum Radiators" },
              "7": { "value": 2.5 },
              "8": { "value": "NT" },
              "10": { "value": "Loose or Baled" },
              "14": { "value": 1250.75 },
              "15": { "value": 17511 },
              "18": { "value": "Van Trailer" },
              "19": { "value": 40 },
              "20": { "value": 1.5 }
            },
            {
              "3": { "value": 502 },
              "6": { "value": "Copper Pipe" },
              "8": { "value": "" },
              "10": { "value": "Loose or Bailed" },
              "15": { "value": 17511 }
            }
          ],
          "fields": [],
          "metadata": { "numRecords": 2, "skip": 0, "totalRecords": 2 }
        }
        """;

    /// <summary>The contacts of supplier 17511 (sample values), deliberately not in display order.</summary>
    public const string Contacts = """
        {
          "data": [
            { "3": { "value": 61 }, "29": { "value": 17511 }, "20": { "value": "Smith" }, "18": { "value": "Ana" }, "25": { "value": "Buyer" }, "22": { "value": "" }, "15": { "value": "(407) 555-0101" }, "17": { "value": "ana@example.com" }, "21": { "value": "" }, "46": { "value": false } },
            { "3": { "value": 42 }, "29": { "value": 17511 }, "20": { "value": "Esteves" }, "18": { "value": "David" }, "25": { "value": "Owner" }, "22": { "value": "(321) 356-4622" }, "15": { "value": "(321) 555-0199" }, "17": { "value": "pipoe720@hotmail.com" }, "21": { "value": "Prefers texts." }, "46": { "value": true } },
            { "3": { "value": 55 }, "29": { "value": 17511 }, "20": { "value": "brown" }, "18": { "value": "Lee" }, "46": { "value": false } }
          ],
          "fields": [],
          "metadata": { "numRecords": 3, "skip": 0, "totalRecords": 3 }
        }
        """;

    /// <summary>The call notes of supplier 17511 (sample values), deliberately not in date order.</summary>
    public const string CallNotes = """
        {
          "data": [
            { "1": { "value": "2026-09-02T15:04:05Z" }, "3": { "value": 801 }, "17": { "value": "Left a voicemail." }, "19": { "value": 17511 } },
            { "1": { "value": "2026-10-06T18:30:00Z" }, "3": { "value": 845 }, "17": { "value": "Spoke to David; wants Net 5." }, "19": { "value": 17511 } },
            { "1": { "value": "2026-09-20T13:00:00Z" }, "3": { "value": 822 }, "17": { "value": "" }, "19": { "value": 17511 } }
          ],
          "fields": [],
          "metadata": { "numRecords": 3, "skip": 0, "totalRecords": 3 }
        }
        """;

    /// <summary>The Other Prospect Information query for record 17511 (sample values); Related Supplier (Office) is empty.</summary>
    public const string OtherProspectInformation = """
        {
          "data": [
            {
              "3": { "value": 17511 },
              "77": { "value": "Cold Call" },
              "152": { "value": "1st Class Auto Salvage - Orlando" },
              "175": { "value": "John Smith" },
              "157": { "value": "" },
              "215": { "value": false }
            }
          ],
          "fields": [],
          "metadata": { "numFields": 6, "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    /// <summary>Supplier 17511's most recent activity (Call Notes table, newest first, top 1; sample values).</summary>
    public const string LatestActivity = """
        {
          "data": [
            { "1": { "value": "2026-10-06T18:30:00Z" }, "3": { "value": 845 }, "19": { "value": 17511 }, "57": { "value": "john@scrapgo.com" } }
          ],
          "fields": [],
          "metadata": { "numFields": 4, "numRecords": 1, "skip": 0, "totalRecords": 3 }
        }
        """;

    /// <summary>The ITS dispatch records linked to supplier 17511 (sample values), deliberately not in date order.</summary>
    public const string DispatchRecords = """
        {
          "data": [
            { "3": { "value": 9001 }, "6": { "value": "L-1001" }, "241": { "value": "Progress Rail" }, "432": { "value": "Atlanta" }, "433": { "value": "GA" }, "28": { "value": "ABC Trucking / Joe" }, "508": { "value": "#1 HMS" }, "378": { "value": 42000.5 }, "14": { "value": "2026-09-01" }, "15": { "value": "2026-09-03" }, "8": { "value": "Delivered" } },
            { "3": { "value": 9007 }, "6": { "value": "L-1007" }, "241": { "value": "Nucor" }, "432": { "value": "" }, "433": { "value": "FL" }, "28": { "value": "" }, "508": { "value": "Shred" }, "378": { "value": 38000 }, "14": { "value": "2026-10-02" }, "15": { "value": "" }, "8": { "value": "On Route" } },
            { "3": { "value": 9004 }, "6": { "value": "L-1004" }, "241": { "value": "" }, "432": { "value": "Tampa" }, "433": { "value": "FL" }, "14": { "value": "2026-09-20" }, "8": { "value": "Lost in transit" } }
          ],
          "fields": [],
          "metadata": { "numRecords": 3, "skip": 0, "totalRecords": 3 }
        }
        """;

    /// <summary>The name list query, first records.</summary>
    public const string NameList = """
        {
          "data": [
            { "3": { "value": 8701 }, "8": { "value": " C & M Car Crushing Inc" } },
            { "3": { "value": 18897 }, "8": { "value": "\"Cash For Junk Cars\" Michael's Auto & Towing" } },
            { "3": { "value": 9583 }, "8": { "value": "1st Class Auto Salvage" } },
            { "3": { "value": 17511 }, "8": { "value": "1st Class Auto Salvage" } }
          ],
          "fields": [ { "id": 3, "label": "Record ID#", "type": "recordid" }, { "id": 8, "label": "Account", "type": "text" } ],
          "metadata": { "numFields": 2, "numRecords": 4, "skip": 0, "totalRecords": 35420 }
        }
        """;

    /// <summary>
    /// ITS Dispatch record 51585 (load 54727) as Quickbase returned it on 2026-11-17,
    /// every load-form field (empty text is <c>""</c>, an empty currency <c>null</c>).
    /// </summary>
    public const string Load54727 = """
        {
          "data": [
            {
              "3": { "value": 51585 }, "6": { "value": "54727" }, "8": { "value": "Delivered" },
              "14": { "value": "2026-10-06" }, "15": { "value": "2026-10-07" }, "21": { "value": "94004" },
              "28": { "value": "AMERICAN LOGISTICS, INC." }, "32": { "value": 1350.0 }, "41": { "value": "Flatbed" },
              "378": { "value": 19.02 }, "379": { "value": 16.98214285714286 }, "386": { "value": 3804.0 },
              "398": { "value": 114.54 }, "424": { "value": "1st Class Auto Salvage" }, "430": { "value": "Apopka" },
              "431": { "value": "FL" }, "445": { "value": null },
              "465": { "value": "https://scrapgo-9114.quickbase.com/db/bqrcgnatz?a=dr&rid=17511" },
              "466": { "value": 38040.0 }, "496": { "value": 68120.0 }, "497": { "value": 30080.0 },
              "502": { "value": "1100131937" }, "512": { "value": 200.0 }, "517": { "value": 277.0 },
              "555": { "value": 145.04 }, "556": { "value": -182.97 }, "559": { "value": "True" },
              "563": { "value": 44000.0 }, "570": { "value": -182.97 }, "572": { "value": "2026-10-16" },
              "579": { "value": "" }, "580": { "value": false }, "593": { "value": "" },
              "607": { "value": 7.44 }, "622": { "value": "1300" }
            }
          ],
          "fields": [],
          "metadata": { "numRecords": 1, "skip": 0, "totalRecords": 1 }
        }
        """;

    public const string Empty ="""{ "data": [], "fields": [], "metadata": { "numRecords": 0, "skip": 0, "totalRecords": 0 } }""";
}
