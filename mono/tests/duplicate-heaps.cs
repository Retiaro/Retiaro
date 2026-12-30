// Obfuscators add heaps with the name of a real one. .NET Framework uses the last heap of each name,
// except when there is a heap named #- or #Schema: it uses the first one then.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;

class Tests
{
	class Heap
	{
		public string Name;
		public byte[] Data;
	}

	static byte[] image, header;
	static int cli, room, room_rva, room_size;
	static List<Heap> heaps = new List<Heap> ();

	static int Read (int offset)
	{
		return BitConverter.ToInt32 (image, offset);
	}

	static void CreateAssembly (string dir)
	{
		var name = new AssemblyName ("duplicate-heaps-lib");
		var builder = AppDomain.CurrentDomain.DefineDynamicAssembly (name, AssemblyBuilderAccess.Save, dir);
		var module = builder.DefineDynamicModule (name.Name, name.Name + ".dll");
		var type = module.DefineType ("Lib", TypeAttributes.Public);
		var il = type.DefineMethod ("Text", MethodAttributes.Public | MethodAttributes.Static, typeof (string), Type.EmptyTypes).GetILGenerator ();
		il.Emit (OpCodes.Ldstr, "text");
		il.Emit (OpCodes.Ret);
		type.CreateType ();
		/* The metadata which this test writes goes in this resource */
		module.DefineManifestResource ("room", new MemoryStream (Enumerable.Repeat ((byte)0xaa, 20000).ToArray ()), ResourceAttributes.Public);
		builder.Save (name.Name + ".dll");
		image = File.ReadAllBytes (Path.Combine (dir, name.Name + ".dll"));
	}

	static void ReadHeaps ()
	{
		int pe = Read (0x3c);
		int optional = pe + 24;
		int directories = optional + (BitConverter.ToUInt16 (image, optional) == 0x20b ? 112 : 96);
		int section = optional + BitConverter.ToUInt16 (image, pe + 20);
		int delta = Read (section + 20) - Read (section + 12);

		cli = Read (directories + 14 * 8) + delta;
		room = Enumerable.Range (0, image.Length / 4).Select (i => i * 4).First (i => image.Skip (i).Take (1000).All (b => b == 0xaa));
		room_rva = room - delta;
		room_size = 19990;

		int metadata = Read (cli + 8) + delta;
		int pos = metadata + 16 + Read (metadata + 12);
		header = image.Skip (metadata).Take (pos + 2 - metadata).ToArray ();
		int count = BitConverter.ToUInt16 (image, pos + 2);
		pos += 4;
		for (int i = 0; i < count; ++i) {
			int length = Array.IndexOf (image, (byte)0, pos + 8) - pos - 8;
			heaps.Add (new Heap {
				Name = Encoding.ASCII.GetString (image, pos + 8, length),
				Data = image.Skip (metadata + Read (pos)).Take (Read (pos + 4)).ToArray ()
			});
			pos += 8 + (length + 4) / 4 * 4;
		}
	}

	static Assembly Load (List<Heap> list)
	{
		var stream = new MemoryStream ();
		var writer = new BinaryWriter (stream);
		int pos = header.Length + 2 + list.Sum (heap => 8 + (heap.Name.Length + 4) / 4 * 4);

		writer.Write (header);
		writer.Write ((short)list.Count);
		foreach (var heap in list) {
			writer.Write (pos);
			writer.Write (heap.Data.Length);
			writer.Write (Encoding.ASCII.GetBytes (heap.Name.PadRight ((heap.Name.Length + 4) / 4 * 4, '\0')));
			pos += (heap.Data.Length + 3) / 4 * 4;
		}
		foreach (var heap in list) {
			writer.Write (heap.Data);
			writer.Write (new byte [(4 - heap.Data.Length % 4) % 4]);
		}

		var copy = (byte[])image.Clone ();
		if (stream.Length > room_size)
			throw new Exception ("The resource is too small");
		stream.ToArray ().CopyTo (copy, room);
		BitConverter.GetBytes (room_rva).CopyTo (copy, cli + 8);
		BitConverter.GetBytes ((int)stream.Length).CopyTo (copy, cli + 12);
		return Assembly.Load (copy);
	}

	static bool Works (Action<List<Heap>> change)
	{
		var list = heaps.ToList ();
		change (list);
		try {
			return (string)Load (list).GetType ("Lib").GetMethod ("Text").Invoke (null, null) == "text";
		} catch (BadImageFormatException) {
			return false;
		} catch (TargetInvocationException) {
			return false;
		}
	}

	static int Main ()
	{
		string dir = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ());
		Directory.CreateDirectory (dir);
		try {
			CreateAssembly (dir);
		} finally {
			Directory.Delete (dir, true);
		}
		ReadHeaps ();

		if (!Works (list => { }))
			return 1;

		foreach (string name in new [] { "#Strings", "#Blob", "#US", "#GUID" }) {
			var fake = new Heap { Name = name, Data = new byte [4] };
			if (!Works (list => list.Insert (0, fake))) {
				Console.WriteLine ("{0} before the real one", name);
				return 2;
			}
			if (!Works (list => { list.Add (fake); list.Add (new Heap { Name = "#Schema", Data = new byte [1] }); })) {
				Console.WriteLine ("{0} after the real one, with #Schema", name);
				return 3;
			}
			if (!Works (list => { list [list.FindIndex (heap => heap.Name == "#~")] = new Heap { Name = "#-", Data = heaps.Find (heap => heap.Name == "#~").Data }; list.Add (fake); })) {
				Console.WriteLine ("{0} after the real one, with #-", name);
				return 4;
			}
		}

		/* The name of the module is in the zeros at the end of the heap */
		if (!Works (list => {
			int strings = list.FindIndex (heap => heap.Name == "#Strings"), tables = list.FindIndex (heap => heap.Name == "#~");
			var data = (byte[])list [tables].Data.Clone ();
			int rows = Enumerable.Range (0, 64).Count (i => (BitConverter.ToInt64 (data, 8) >> i & 1) != 0);
			BitConverter.GetBytes ((short)(list [strings].Data.Length + 4)).CopyTo (data, 24 + rows * 4 + 2);
			list [tables] = new Heap { Name = "#~", Data = data };
			list [strings] = new Heap { Name = "#Strings", Data = list [strings].Data.Concat (new byte [8]).ToArray () };
		}))
			return 7;

		if (Works (list => list.Add (new Heap { Name = "#Strings", Data = new byte [4] })))
			return 5;
		if (Works (list => list.RemoveAll (heap => heap.Name == "#Strings")))
			return 6;
		return 0;
	}
}
