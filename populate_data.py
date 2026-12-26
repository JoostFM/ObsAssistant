import csv
import json
import uuid
import os

csv_path = r'D:\Repos\GiHub-JoostFM\ObsAssistant\data\source\jammin100 2026.csv'
json_path = r'D:\Repos\GiHub-JoostFM\ObsAssistant\src\ObsAssistant.WinForms\bin\Debug\net10.0-windows\content_items.json'

items = []

with open(csv_path, mode='r', encoding='utf-8') as f:
    # Using semicolon as delimiter as seen in the file
    reader = csv.reader(f, delimiter=';')
    header = next(reader) # Skip header

    for row in reader:
        if len(row) >= 3:
            # Positie;Artiest;Titel;Jaar;Stemmen;Punten
            # Row example: 1;Luther Vandross;Never Too Much;1981;11;88
            item = {
                "Id": row[0],
                "Title": row[2],
                "Type": "Track",
                "Artist": row[1],
                "ArtworkPath": row[1] + " - " + row[2] + ".jpg",
                "HostName": "-"
            }
            items.append(item)

with open(json_path, mode='w', encoding='utf-8') as f:
    json.dump(items[::-1], f, indent=4)

print(f"Successfully wrote {len(items)} items to {json_path}")
