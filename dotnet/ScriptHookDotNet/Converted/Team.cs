using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Multiplayer {
public sealed partial class Team {
private int pID;
public Team(int ID) {
this.pID= ID;
}
public int ID {
get {
return pID;
}
}
public int MemberCount {
get {
return Nat.GET_NO_OF_PLAYERS_IN_TEAM(pID);
}
}
public int ColorID {
get {
throw new System.NotImplementedException("Team::ColorID::get");
return 0;
}
set {
throw new System.NotImplementedException("Team::ColorID::set");
}
}
public System.Drawing.Color Color {
get {
int R= 0;
int G= 0;
int B= 0;
Nat.GET_TEAM_RGB_COLOUR(pID, ref R, ref G, ref B);
return System.Drawing.Color.FromArgb(R, G, B);
}
}
public GTA.RelationshipGroup RelationshipGroup {
get {
if(ID<0)return GTA.RelationshipGroup.Player;
return (GTA.RelationshipGroup)(((int)(GTA.RelationshipGroup.NetworkTeam_1))+ID);
}
}
public static bool operator ==(Team left, Team right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
if(Object.ReferenceEquals(right, null))return false;
return (left.ID== right.ID);
}
public static bool operator !=(Team left, Team right) {
return !(left== right);
}
}
}
}
