This project involves the development of a multiplayer first-person shooter (FPS) game where all game logic is validated by a trusted, authoritative server. The primary aim is to create a system where client-side data is sent to the server for processing.

A key deliverable is a separate, web-based "Peer Review Dashboard." This dashboard will display a curated subset of game data. The data presented will be sufficient for peers or moderators to identify cheating behaviors (e.g., aimbots, wallhacks) without revealing sensitive, real-time tactical information that could grant an unfair in-game advantage to an observer.



This document provides a complete walkthrough for implementing all post-interim features, including server-side systems, data logging, and cheat countermeasures.

Part 1: Initial Setup & Prerequisites

Project State: Ensure your Unity project contains the ten original scripts (PlayerController, PlayerLookController, PlayerShooting, PlayerHealth, AimbotController, SpawnManager, NetworkUI, PlayerCameraControl, PlayerHealthUI, TracerCleanup).

Input Actions: Confirm your Unity Input Action Asset has the following actions defined: Move, Jump, Look, Fire, and Aimbot.

Database Library:

Navigate to the sqlite-net GitHub repository and download the single source file named SQLite.cs.

Place this SQLite.cs file inside your Assets/scripts folder. This will be your cross-platform database library.

Part 2: Implementing Server-Side Lag Compensation

Objective: To ensure fair hit detection by validating shots against historical player positions.

Create Lag Compensation Manager:

Create a new C# script named LagCompensationManager.cs.

Create a new empty GameObject in your scene named _LagCompensationManager.

Add the LagCompensationManager component to the _LagCompensationManager GameObject.

Configure Player Prefab:

Select your Player prefab.

In the Inspector, find the NetworkTransform component.

Ensure the Interpolate checkbox is ticked.

Modify PlayerHealth.cs:

Open the PlayerHealth.cs script.

In the OnNetworkSpawn method, within the if (IsServer) block, add a call to register the player with the lag manager: LagCompensationManager.Instance.TrackPlayer(NetworkObjectId, transform);.

In the OnNetworkDespawn method, within the if (IsServer) block, add a call to de-register the player: LagCompensationManager.Instance.StopTrackingPlayer(NetworkObjectId);.

Modify PlayerShooting.cs:

Open the PlayerShooting.cs script.

Modify the FireServerRpc method to accept a float clientTimestamp and Vector3 clientPosition as parameters, along with ServerRpcParams.

In the Update method, change the call to FireServerRpc to pass (float)NetworkManager.Singleton.LocalTime.Time and transform.position.

Inside FireServerRpc, wrap the raycasting logic in a try...finally block.

Inside the try block, before the raycast, call LagCompensationManager.Instance.RewindToTimestamp(clientTimestamp, shooterId);.

Inside the finally block, call LagCompensationManager.Instance.RestorePlayerPositions();.

Part 3: Building the Data Pipeline & Forensic Logging

Objective: To capture and store gameplay events in a database for later analysis.

Create Data Schemas:

Create a new C# script named LogEventSchemas.cs.

This script should not inherit from MonoBehaviour.

Define three public class objects inside this file: ShotEvent, PlayerDamagedEvent, and PlayerAimUpdateEvent.

Use the SQLite library's attributes ([Table("...")], [PrimaryKey], [AutoIncrement]) to define the database structure within these classes.

Create Logging Service:

Create a new C# script named LoggingService.cs.

Create a new empty GameObject in your scene named _LoggingService.

Add the LoggingService component to the _LoggingService GameObject.

Instrument Gameplay Scripts:

Modify PlayerHealth.cs:

Change the TakeDamage method signature to also accept a ulong attackerId and Vector3 hitPosition.

Inside TakeDamage, after health is reduced, create a new PlayerDamagedEvent object, populate it with the data, and call LoggingService.Instance.LogPlayerDamaged().

Modify PlayerShooting.cs:

Inside FireServerRpc, after performing the rewind, create a new ShotEvent object, populate it with the ray's origin and direction, and call LoggingService.Instance.LogShotFired().

Update the call to playerHealth.TakeDamage() to pass the required shooterId and hitInfo.point.

Modify PlayerLookController.cs:

Add a new [ServerRpc] method called UpdateAimDirectionServerRpc that accepts a Quaternion.

In the Update method (or OwnerHandleLook if you've already done Part 6), after the camera rotation is calculated, call this new RPC, passing it the camera's rotation.

Inside the RPC, create a new PlayerAimUpdateEvent and call LoggingService.Instance.LogPlayerAimUpdate().

Part 4: Server Hardening & Security Checks

Objective: To add secondary, explicit checks to enhance server security.

Modify PlayerController.cs:

Add a private Vector3 lastPosition field.

In OnNetworkSpawn, inside the if (IsServer) block, initialize lastPosition = transform.position;.

At the end of the SubmitInputsServerRpc method, calculate the Vector3.Distance between lastPosition and the new transform.position.

Compare this distance against the maximum possible distance (moveSpeed * Time.deltaTime plus a tolerance). If it's greater, log a security warning.

Update lastPosition = transform.position; at the very end.

Modify PlayerShooting.cs:

Add a serialized float field for maxShotOriginDiscrepancy.

Inside FireServerRpc, before the try...finally block, get the shooter's server-authoritative position using NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(shooterId).transform.position.

Compare the distance between the server position and the clientPosition passed into the RPC.

If the distance is greater than maxShotOriginDiscrepancy, log a warning and return immediately to reject the shot.

Part 5: Server-Side Culling & Wallhack Countermeasure

Objective: To prevent clients from receiving data about occluded players, thereby defeating wallhacks.

Create Server GameManager:

Create a new C# script named ServerGameManager.cs.

Create a new empty GameObject in your scene named _ServerSystems.

Add the ServerGameManager component to it.

Create Visibility Config:

Create a new C# script named VisibilityConfig.cs.

Add the VisibilityConfig component to the _ServerSystems GameObject.

In the Inspector for _ServerSystems, find the Occlusion Layers field on the Visibility Config component. Select all layers that represent solid obstacles (e.g., "Default", "Environment"). Do not select your "Player" layer.

Create Visibility Manager:

Create a new C# script named VisibilityManager.cs.

This script should be a plain C# class and not inherit from MonoBehaviour.

Modify PlayerHealth.cs:

In OnNetworkSpawn (inside the server block), add a call to VisibilityManager.Instance.TrackPlayer(this.NetworkObject);.

In OnNetworkDespawn (inside the server block), add a call to VisibilityManager.Instance.StopTrackingPlayer(this.NetworkObject);.

Create Heuristics Engine:

Create a new C# script named HeuristicsEngine.cs.

Add the HeuristicsEngine component to your _ServerSystems GameObject.

Modify LoggingService.cs:

Inside the LogPlayerAimUpdate method, after inserting the data into the database, add a call to HeuristicsEngine.Instance.AnalyzeAimUpdate(aimEvent);.

Create Wallhack Cheat:

Create a new C# script named WallhackController.cs.

Add this component to your Player prefab.

Part 6: Fixing Client Controls (Manual Rotation Sync)

Objective: To resolve client movement and look authority issues.

Configure Player Prefab:

Select your Player prefab.

Find the NetworkTransform component.

Untick the checkbox for Sync Rotation.

Modify PlayerLookController.cs:

Add a NetworkVariable<Quaternion> to sync the body's rotation. Set its NetworkVariableWritePermission to Owner.

Refactor the Update method.

If IsOwner, read input, apply yaw rotation to the transform, and update the NetworkVariable. The pitch (up/down) rotation should still be applied only to the local camera transform.

If !IsOwner, read the value from the NetworkVariable and apply it directly to the transform.rotation.

Part 7: Setting Up the Web Dashboard

Objective: To create an external application that visualizes the data captured by the game.

Create Project Folder: Outside your Unity project, create a new folder (e.g., FYP_Dashboard).

Install Python Libraries: Open a terminal/command prompt, navigate to this new folder, and run pip install Flask Flask-Cors.

Create Files: Inside the FYP_Dashboard folder, create three files:

api.py

index.html

dashboard.js

Run the System:

Start your Unity game in Host mode and play a session to generate a .sqlite database file.

Copy the latest .sqlite file from your Unity project's root folder into the FYP_Dashboard folder.

Run the Python API server using python api.py in the terminal.

Open the index.html file in a web browser. It should connect to your API and display the shot heatmap.