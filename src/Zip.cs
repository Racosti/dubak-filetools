// Dubak Tech File Tools - rozpakowywanie ZIP (Deflate/Store, ZIP64, ZipCrypto, długie ścieżki, ochrona przed traversal).
// Rdzeń przeniesiony 1:1 z przetestowanego modułu PowerShell (DubakZipSuite51).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace DubakTech
{
public sealed class ZipExtractor {
 static uint[] table=Table();
 static uint[] Table(){uint[] t=new uint[256];for(uint i=0;i<256;i++){uint c=i;for(int j=0;j<8;j++)c=(c&1)!=0?0xEDB88320U^(c>>1):c>>1;t[i]=c;}return t;}
 static uint Crc(uint c,byte b){return table[(c^b)&255]^(c>>8);}
 class Keys {uint a=0x12345678,b=0x23456789,c=0x34567890;
 public void Update(byte p){a=Crc(a,p);b=unchecked((b+(byte)a)*134775813U+1);c=Crc(c,(byte)(b>>24));}
 public byte Decode(byte v){uint t=c|2;byte p=(byte)(v^((t*(t^1))>>8));Update(p);return p;}}

 class PayloadStream : Stream {
  Stream source; long remaining; Keys keys;
  public PayloadStream(Stream s,long length,Keys k){source=s;remaining=length;keys=k;}
  public override int Read(byte[] b,int offset,int count){
   if(remaining==0)return 0;
   int n=source.Read(b,offset,(int)Math.Min((long)count,remaining));
   if(n==0)throw new EndOfStreamException("Niepelny wpis ZIP.");
   if(keys!=null)for(int i=0;i<n;i++)b[offset+i]=keys.Decode(b[offset+i]);
   remaining-=n;return n;
  }
  public override bool CanRead{get{return true;}}public override bool CanWrite{get{return false;}}public override bool CanSeek{get{return false;}}
  public override long Length{get{throw new NotSupportedException();}}public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
  public override void Flush(){}public override long Seek(long o,SeekOrigin k){throw new NotSupportedException();}public override void SetLength(long n){throw new NotSupportedException();}public override void Write(byte[] b,int o,int n){throw new NotSupportedException();}
 }

 class Entry{public ushort Flags,Method,Time;public uint CRC;public ulong Compressed,Size,Offset;public string Name;}
 static byte[] Bytes(BinaryReader r,int n){byte[] b=r.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException();return b;}
 string Name(byte[] b,ushort flags,byte[] extra){
 // Prefer the verified Info-ZIP Unicode Path extra field.
 for(int i=0;i+4<=extra.Length;){int id=BitConverter.ToUInt16(extra,i),len=BitConverter.ToUInt16(extra,i+2);i+=4;if(i+len>extra.Length)break;
 if(id==0x7075 && len>=5 && extra[i]==1){uint crc=0xffffffff;foreach(byte v in b)crc=Crc(crc,v);if((crc^0xffffffff)==BitConverter.ToUInt32(extra,i+1))return new UTF8Encoding(false,true).GetString(extra,i+5,len-5);}i+=len;}
 if((flags&0x800)!=0)return new UTF8Encoding(false,true).GetString(b);
 try{return new UTF8Encoding(false,true).GetString(b);}catch{}
 // CP852 is the default for unmarked legacy Polish archives.
 Encoding e; try { e = Encoding.GetEncoding(LegacyCodePage); } catch (Exception) { e = Encoding.GetEncoding(28591); } return e.GetString(b);
 }
 public int LegacyCodePage=852;
 public long Written=0;
 public long MaxBytes=20L*1024*1024*1024;
 public int Extract(string archive,string dest,string password){
 string root=Fs.Full(dest).TrimEnd('\\')+"\\";Fs.Mkdir(root);
 using(FileStream fs=Fs.OpenRead(archive))using(BinaryReader r=new BinaryReader(fs)){
 int tailLen=(int)Math.Min(fs.Length,65557);fs.Position=fs.Length-tailLen;byte[] tail=Bytes(r,tailLen);int end=-1;
 for(int i=tailLen-22;i>=0;i--){if(BitConverter.ToUInt32(tail,i)==0x06054b50 && i+22+BitConverter.ToUInt16(tail,i+20)==tailLen){end=i;break;}}
 if(end<0)throw new InvalidDataException("Nieprawidlowy ZIP.");
 if(BitConverter.ToUInt16(tail,end+4)!=0 || BitConverter.ToUInt16(tail,end+6)!=0)throw new NotSupportedException("ZIP wieloczesciowy nie jest obslugiwany.");
 ulong count=BitConverter.ToUInt16(tail,end+10);ulong offset=BitConverter.ToUInt32(tail,end+16);
 if(count==65535 || offset==0xffffffff){
  long eocd=fs.Length-tailLen+end;
  if(eocd<20)throw new InvalidDataException("Brak lokalizatora ZIP64.");
  fs.Position=eocd-20;
  if(r.ReadUInt32()!=0x07064b50)throw new InvalidDataException("Brak lokalizatora ZIP64.");
  if(r.ReadUInt32()!=0)throw new NotSupportedException("ZIP wieloczesciowy.");
  ulong zip64pos=r.ReadUInt64();if(r.ReadUInt32()!=1)throw new NotSupportedException("ZIP wieloczesciowy.");
  if(zip64pos>(ulong)fs.Length-56)throw new InvalidDataException("Bledny adres ZIP64.");
  fs.Position=(long)zip64pos;
  if(r.ReadUInt32()!=0x06064b50)throw new InvalidDataException("Bledny naglowek ZIP64.");
  r.ReadUInt64();r.ReadUInt16();r.ReadUInt16();
  if(r.ReadUInt32()!=0 || r.ReadUInt32()!=0)throw new NotSupportedException("ZIP wieloczesciowy.");
  ulong diskCount=r.ReadUInt64();count=r.ReadUInt64();if(diskCount!=count)throw new NotSupportedException("ZIP wieloczesciowy.");
  r.ReadUInt64();offset=r.ReadUInt64();
 }
 if(count>1000000 || offset>(ulong)fs.Length)throw new InvalidDataException("Nieprawidlowy katalog ZIP.");
 fs.Position=(long)offset;List<Entry> entries=new List<Entry>();
 for(ulong i=0;i<count;i++){
 if(r.ReadUInt32()!=0x02014b50)throw new InvalidDataException("Uszkodzony katalog ZIP.");
 r.ReadUInt16();r.ReadUInt16();Entry e=new Entry();e.Flags=r.ReadUInt16();e.Method=r.ReadUInt16();e.Time=r.ReadUInt16();r.ReadUInt16();e.CRC=r.ReadUInt32();e.Compressed=r.ReadUInt32();e.Size=r.ReadUInt32();int n=r.ReadUInt16(),x=r.ReadUInt16(),c=r.ReadUInt16();ushort disk=r.ReadUInt16();r.ReadUInt16();uint attrs=r.ReadUInt32();e.Offset=r.ReadUInt32();
 if(disk!=0)throw new NotSupportedException("ZIP wieloczesciowy.");
 if(((attrs>>16)&0xF000)==0xA000)throw new InvalidDataException("Dowiazania w ZIP nie sa dozwolone.");
 byte[] raw=Bytes(r,n);byte[] extra=Bytes(r,x);Bytes(r,c);
 bool needs64=e.Size==0xffffffff || e.Compressed==0xffffffff || e.Offset==0xffffffff;
 if(needs64){
  bool found=false;
  for(int j=0;j+4<=extra.Length;){
   int id=BitConverter.ToUInt16(extra,j),len=BitConverter.ToUInt16(extra,j+2);j+=4;
   if(j+len>extra.Length)throw new InvalidDataException("Uszkodzone pole ZIP64.");
   if(id==1){
    int pos=j,limit=j+len;
    if(e.Size==0xffffffff){if(pos+8>limit)throw new InvalidDataException("Brak rozmiaru ZIP64.");e.Size=BitConverter.ToUInt64(extra,pos);pos+=8;}
    if(e.Compressed==0xffffffff){if(pos+8>limit)throw new InvalidDataException("Brak rozmiaru ZIP64.");e.Compressed=BitConverter.ToUInt64(extra,pos);pos+=8;}
    if(e.Offset==0xffffffff){if(pos+8>limit)throw new InvalidDataException("Brak adresu ZIP64.");e.Offset=BitConverter.ToUInt64(extra,pos);}
    found=true;break;
   }j+=len;
  }
  if(!found)throw new InvalidDataException("Brak wymaganego pola ZIP64.");
 }
 e.Name=Name(raw,e.Flags,extra);entries.Add(e);
 }
 int done=0;foreach(Entry e in entries){
 string name=e.Name.Replace('/','\\');
 if(name.StartsWith("\\") || name.Contains(":"))throw new InvalidDataException("Niedozwolona sciezka ZIP.");
 string target=Fs.Full(root+name);
 if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Niebezpieczna sciezka ZIP.");
 if(name.EndsWith("\\")){Fs.Mkdir(target);continue;}
 if(e.Method!=0 && e.Method!=8)throw new NotSupportedException("Obslugiwane sa ZIP Deflate / Store, bez AES.");
 if((e.Flags&0x40)!=0)throw new NotSupportedException("Silne szyfrowanie nie jest obslugiwane.");
 if(e.Compressed>(ulong)long.MaxValue || e.Size>(ulong)long.MaxValue)throw new InvalidDataException("Nieprawidlowy rozmiar wpisu ZIP.");
 if(e.Size>(ulong)(MaxBytes-Written))throw new IOException("Osiagnieto limit 20 GB danych wynikowych.");
 if(e.Offset>(ulong)fs.Length)throw new InvalidDataException("Bledny adres wpisu ZIP.");
 fs.Position=(long)e.Offset;if(r.ReadUInt32()!=0x04034b50)throw new InvalidDataException("Uszkodzony naglowek.");
 fs.Position+=22;int ln=r.ReadUInt16(),le=r.ReadUInt16();fs.Position+=ln+le;
 long payloadLength=(long)e.Compressed;
 Keys keys=null;
 if((e.Flags&1)!=0){
  if(payloadLength<12)throw new InvalidDataException("Uszkodzony zaszyfrowany plik.");
  keys=new Keys();foreach(byte v in Encoding.UTF8.GetBytes(password??""))keys.Update(v);
  byte[] header=Bytes(r,12);for(int i=0;i<12;i++)header[i]=keys.Decode(header[i]);
  byte check=(e.Flags&8)!=0?(byte)(e.Time>>8):(byte)(e.CRC>>24);
  if(header[11]!=check)throw new UnauthorizedAccessException("Nieprawidlowe haslo lub kodowanie hasla.");
  payloadLength-=12;
 }

 Fs.Mkdir(Fs.Parent(target));
 string temp=Fs.Parent(target)+"\\.dubak_"+Guid.NewGuid().ToString("N")+".tmp";
 try{
 uint crc=0xffffffff;long size=0;
 using(Stream input=new PayloadStream(fs,payloadLength,keys))
 using(Stream decoded=e.Method==8?(Stream)new DeflateStream(input,CompressionMode.Decompress):input)
 using(FileStream output=Fs.Create(temp)){
 byte[] block=new byte[65536];int read;while((read=decoded.Read(block,0,block.Length))>0){size+=read;if((ulong)size>e.Size || Written+read>MaxBytes)throw new InvalidDataException("Przekroczony rozmiar wpisu ZIP.");for(int j=0;j<read;j++)crc=Crc(crc,block[j]);output.Write(block,0,read);Written+=read;}}
 if((ulong)size!=e.Size || (crc^0xffffffff)!=e.CRC)throw new InvalidDataException("Bledna suma kontrolna pliku.");
 Fs.Move(temp,target);done++;
 }finally{if(Fs.Exists(temp))Fs.Delete(temp);}
 }return done;
 }}
}

public sealed class ZipTreeResult { public int Ok; public int Errors; public string Log; public string Output; }

public static class ZipTree
{
 /// <summary>Rozpakowuje archiwum i rekurencyjnie archiwa wewnętrzne (te usuwa po udanym wypakowaniu). Limity: 1000 archiwów, 20 poziomów.</summary>
 public static ZipTreeResult Expand(ZipExtractor zip,string archive,string destination,string password,string log,Action<string> progress)
 {
  Queue<string[]> q=new Queue<string[]>();
  q.Enqueue(new[]{archive,destination,"0"});
  int ok=0,bad=0,total=0;
  while(q.Count>0){
   string[] job=q.Dequeue();total++;
   if(total>1000)throw new IOException("Limit 1000 archiwów.");
   int depth=int.Parse(job[2]);
   try{
    if(depth>20)throw new IOException("Limit 20 poziomów ZIP.");
    if(progress!=null)progress("Rozpakowywanie: "+Fs.Name(job[0]));
    zip.Extract(job[0],job[1],password);
    foreach(string zipPath in Fs.Zips(job[1])){
     int slash=zipPath.LastIndexOf('\\');string parent=zipPath.Substring(0,slash);string leaf=zipPath.Substring(slash+1);
     string stem=leaf.Substring(0,leaf.Length-4).TrimEnd(' ','.');
     if(stem.Length==0)stem="Archiwum";
     string target=parent+"\\"+stem;string b=target;int i=2;
     while(Fs.Exists(target)){target=b+" ("+i+")";i++;}
     q.Enqueue(new[]{zipPath,target,(depth+1).ToString()});
    }
    if(depth>0)Fs.Delete(job[0]);
    ok++;Fs.AppendLine(log,"OK | "+job[0]);
   }catch(Exception ex){bad++;Fs.AppendLine(log,"B\u0141\u0104D | "+job[0]+" | "+ex.Message);}
  }
  ZipTreeResult r=new ZipTreeResult();r.Ok=ok;r.Errors=bad;r.Log=log;return r;
 }
}
}
