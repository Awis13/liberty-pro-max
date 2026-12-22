using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class BaseCollection<T> : System.Collections.Generic.IList<T> {
protected virtual bool isReadOnly() {
return false;
}
protected abstract void pAdd(T item);
protected abstract void pInsert(int index, T item);
protected abstract bool pRemove(T item);
protected abstract void pRemoveAt(int index);
protected abstract void pClear();
protected virtual void pAddRange(System.Collections.Generic.IEnumerable<T> collection) {
foreach(T item in collection){
pAdd(item);
}
}
public abstract T this[int index] {
get;
set;
}
public abstract int Count {
get;
}
public abstract bool Contains(T item);
public abstract int IndexOf(T item);
public abstract System.Collections.Generic.IEnumerator<T> GetEnumerator();
private void Change() {
if(isReadOnly())throw new NotSupportedException("The collection is read-only.");
}
void IList<T>.Insert(int index, T item) {
Change();
pInsert(index, item);
}
void IList<T>.RemoveAt(int index) {
Change();
pRemoveAt(index);
}
void ICollection<T>.Add(T item) {
Change();
pAdd(item);
}
bool ICollection<T>.Remove(T item) {
Change();
return pRemove(item);
}
void ICollection<T>.Clear() {
Change();
pClear();
}
bool ICollection<T>.IsReadOnly => isReadOnly();
public abstract void CopyTo(int Index, T[] TargetArray, int TargetIndex, int Count);
public void CopyTo(T[] Array, int ArrayIndex) {
CopyTo(0, Array, ArrayIndex, Count);
}
public T[] ToArray() {
T[] ary= new T[Count];
CopyTo(0, ary, 0, Count);
return ary;
}
System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() {
return GetEnumerator();
}
}
public abstract partial class ReadOnlyCollection<T> : BaseCollection<T> {
protected System.Collections.Generic.List<T> pList;
public ReadOnlyCollection() {
pList= new System.Collections.Generic.List<T>();
}
protected override bool isReadOnly() {
return true;
}
protected override void pAdd(T item) {
pList.Add(item);
}
protected override void pInsert(int index, T item) {
pList.Insert(index, item);
}
protected override bool pRemove(T item) {
return pList.Remove(item);
}
protected override void pRemoveAt(int index) {
pList.RemoveAt(index);
}
protected override void pClear() {
pList.Clear();
}
public override T this[int index] {
get {
return pList[index];
}
set {
pList[index]= value;
}
}
public override int Count {
get {
return pList.Count;
}
}
public override bool Contains(T item) {
return pList.Contains(item);
}
public override int IndexOf(T item) {
return pList.IndexOf(item);
}
public override void CopyTo(int Index, T[] TargetArray, int TargetIndex, int Count) {
pList.CopyTo(Index, TargetArray, TargetIndex, Count);
}
public override System.Collections.Generic.IEnumerator<T> GetEnumerator() {
return pList.GetEnumerator();
}
}
public partial class Collection<T> : ReadOnlyCollection<T> {
protected override bool isReadOnly() {
return false;
}
public void Add(T item) {
pAdd(item);
}
public void AddRange(System.Collections.Generic.IEnumerable<T> collection) {
pAddRange(collection);
}
public void Insert(int index, T item) {
pInsert(index, item);
}
public bool Remove(T item) {
return pRemove(item);
}
public void RemoveAt(int index) {
pRemoveAt(index);
}
public void Clear() {
pClear();
}
}
}
}
