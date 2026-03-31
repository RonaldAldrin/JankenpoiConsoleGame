How to Run
Open Jankenpoi_Game.sln
Choose Jankenpoi_Server Build and run the project.
The server listens on the configured port (default: 5000).
Change the Jankenpoi_Server to Jankenpoi_Client and run 2x for 2 players.

How to play
Choose the row,col and token ("Rock,Paper,Scissors")
After each round, the server updates the grid and scores.
This is set to race to 5 points
Players can vote for a rematch (Y) or quit (N):


Assumptions & Decisions
Game only supports two players.
Moves are applied simultaneously after both players have made their choice.
Rematch logic waits for all players’ votes before resetting or quitting.
WebSocket disconnections are handled gracefully, notifying the remaining player.
Console-based UI is kept simple; no GUI.