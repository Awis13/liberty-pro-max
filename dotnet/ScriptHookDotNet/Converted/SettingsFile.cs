using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial class SettingsFile {
private IniFile instance;
internal SettingsFile(IniFile file) {
instance= file;
}
internal SettingsFile(String Filename) {
instance= new IniFile(Filename);
}
public static SettingsFile Open(String Filename) {
if(String.IsNullOrWhiteSpace(Filename))return null;
String path= Filename;
if(!File.Exists(path)){
path= String.Format("{0}\\scripts\\{1}", Game.InstallFolder, Filename);
if(!File.Exists(path)){
}
}
SettingsFile settings= new SettingsFile(path);
settings.Load();
return settings;
}
public String Filename {
get {
return System.IO.Path.GetFileName(instance.FilePath);
}
}
public void Clear() {
instance.Clear();
}
public void Load() {
instance.Load();
}
public String[] GetCategoryNames() {
return instance.GetSectionNames();
}
public String[] GetValueNames(String Category) {
return instance.GetValueNames(Category);
}
public String[] GetValueNames() {
return GetValueNames(String.Empty);
}
public Vector3 GetValueVector3(String OptionName, String Category, Vector3 DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToVector3(val, DefaultValue);
}
public Vector3 GetValueVector3(String OptionName, String Category) {
return GetValueVector3(OptionName, Category, new Vector3());
}
public Vector3 GetValueVector3(String OptionName) {
return GetValueVector3(OptionName, String.Empty, new Vector3());
}
public bool GetValueBool(String OptionName, String Category, bool DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToBoolean(val, DefaultValue);
}
public bool GetValueBool(String OptionName, bool DefaultValue) {
return GetValueBool(OptionName, String.Empty, DefaultValue);
}
public float GetValueFloat(String OptionName, String Category, float DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToFloat(val, DefaultValue);
}
public float GetValueFloat(String OptionName, float DefaultValue) {
return GetValueFloat(OptionName, String.Empty, DefaultValue);
}
public int GetValueInteger(String OptionName, String Category, int DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToInteger(val, DefaultValue);
}
public int GetValueInteger(String OptionName, int DefaultValue) {
return GetValueInteger(OptionName, String.Empty, DefaultValue);
}
public String GetValueString(String OptionName, String Category, String DefaultValue) {
return instance.GetValue(Category, OptionName, DefaultValue);
}
public String GetValueString(String OptionName, String Category) {
return GetValueString(OptionName, Category, String.Empty);
}
public String GetValueString(String OptionName) {
return GetValueString(OptionName, String.Empty, String.Empty);
}
public System.Windows.Forms.Keys GetValueKey(String OptionName, String Category, System.Windows.Forms.Keys DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToKey(val, DefaultValue);
}
public System.Windows.Forms.Keys GetValueKey(String OptionName, System.Windows.Forms.Keys DefaultValue) {
return GetValueKey(OptionName, String.Empty, DefaultValue);
}
public GTA.Model GetValueModel(String OptionName, String Category, GTA.Model DefaultValue) {
String val= GetValueString(OptionName, Category, String.Empty);
return Helper.StringToModel(val, DefaultValue);
}
public GTA.Model GetValueModel(String OptionName, GTA.Model DefaultValue) {
return GetValueModel(OptionName, String.Empty, DefaultValue);
}
public GTA.Model GetValueModel(String OptionName, String Category) {
return GetValueModel(OptionName, Category, new GTA.Model(0));
}
public GTA.Model GetValueModel(String OptionName) {
return GetValueModel(OptionName, String.Empty, new GTA.Model(0));
}
public bool Save() {
return instance.Save();
}
public bool SaveCopyTo(String Filename) {
try{
System.IO.File.WriteAllText(Filename, instance.ToString());
return true;
}
catch{
return false;
}
}
public void SetValue(String OptionName, String Category, Vector3 Value) {
SetValue(OptionName, Category, Value.ToString(", ", 4));
}
public void SetValue(String OptionName, String Category, bool Value) {
SetValue(OptionName, Category, Value.ToString());
}
public void SetValue(String OptionName, String Category, float Value) {
SetValue(OptionName, Category, Helper.FloatToString(Value, 4));
}
public void SetValue(String OptionName, String Category, int Value) {
SetValue(OptionName, Category, Value.ToString());
}
public void SetValue(String OptionName, String Category, String Value) {
instance.SetValue(Category, OptionName, Value);
}
public void SetValue(String OptionName, String Category, System.Windows.Forms.Keys Value) {
SetValue(OptionName, Category, Value.ToString());
}
public void SetValue(String OptionName, String Category, GTA.Model Value) {
SetValue(OptionName, Category, Value.ToString());
}
public void SetValue(String OptionName, Vector3 Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, bool Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, float Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, int Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, String Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, System.Windows.Forms.Keys Value) {
SetValue(OptionName, String.Empty, Value);
}
public void SetValue(String OptionName, GTA.Model Value) {
SetValue(OptionName, String.Empty, Value);
}
}
}
