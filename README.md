# ObsAssistant

Applicationarchitecture
The basic architecture is described in `docs/architecture.md`. Available skills in dotnet-development, unit-testing and code review must be used.

## Services
The application will be build around a number of services that are used by the user interface and the
A possible setup of the services:
* PlaylistService
* ObsService
* ArtworkService
* ContentService
* UdpListenerService
* ScheduleService
* PersistenceService

# Obs assistant

## Description
The application is a dotnet application that should provide content and images for OBS studio and send command by websockets to OBS. 
The application is to support a live radio broadcast with webcam using OBS
The application provides now playing info and additional information or the names of the show or hosts, and images for artwork and visuals as billboards.
The application can use a playlist as a guideline to be able to switch between different scenes in OBS according to the playlist and the current show. 
When no playlist data is provided, or when a track is shorter or longer than expected, the operator can select the scene in OBS
The application can listen to an event trigger to let OBS switch to predefined scene.
The application should also be able to display a list of tracks planned in the playlist for the current hour.
When no playlist data is provided, the application can be used to select the scene in OBS. 
If needed the order and the item can be modified by the user interface. 
The application should be able to set a default scene or a billboard or visual.
and send a command to OBS to set a scene accordingly.
The application must update images and texts in specified shared folders that are watched by OBS to use.
The application must also use the OBS api to switch scenes.
The application uses a data folder that contains current media and content for obs to display
* Now playing artwork image
* A billboard image (for logo, dj image or other visuals)
* text files
  * now playing info, with artist, title and position. 
  * Current showname + names of the hosts
  * additional info
  * Overview for the last 10 to 15 tracks played with ranking
* Source folder for artwork. Images are manually added
* Source folder for visuals, billboards etc

# Persistence 
Data should be saved in json files.
* List host (djs)
* List used tracks (artist, title and optional year and additional info texts)
* List visuals avaliable
* List scenesOBS avaliable
* Playlist per hour with hosts and the tracks and events with estimated times

# user interface Windows form
The UI should show:
* a list of items for today, with and indication for the items of the current hour and a pointer to the current item
  * An item can be a track or an event like Overview,  billboard, news/ commercial
* With buttons the previous, the current or next item can be selected to show. It triggers to update the files and invoke the OBS api to change the scene
* A clock
  * Current hour with host names
* Buttons to switch scenes
* Mic on/off indicator

The application will be controlled by
* Events
  * Listen to an udp on 192.168.178.4 on port 7250. It receives a short text  LED1_ON or OFF for the microphone. When the mix is on, a scene for the webcam is selected, when off an other scene.
* Timers
  * Every minute check if a playlist change is expected, like the next hour or when the expected items is not current
* UX
  * elements in the windows user interface.
    * playlist (update text and artwork)
	  * current - (re)set information of current item (button)
	  * previous - set information of previous item (button)
	  * next - set information of next item (button)
	  * edit - show item manager (button)
	* billboard
	  * select visual (dropdown)
	  * select scene (button) 
	* Overview 
	  * select scene (button) 
	  * replace overview text (list of the tracks played that hour)

# A module to manage a top 100 numbered playlist
* Import file with tracks, preverably from a google spreadsheet or a csv. It contains columns for ranking, artist and title
* Check every title for artwork. All artwork is in a folder and it should be like artist - title.jpg. artwork will be manually added if missing
* Create playlist per hour
  * the show starts at 10 O'Clock with nr 100 and ends with nr 1.
* item manager: a winform pupup to edit an item or to add information and duration (default duration 5 minutes. Commercials, news and Top of The Hour jingle takes 5 minutes; 


