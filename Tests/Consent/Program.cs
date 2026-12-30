using System;
using System.IO;
using CaptureMado;

static void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}

var dir = Directory.CreateTempSubdirectory("CaptureMado-test-");
try
{
    var record = new ConsentRecord(dir.FullName);
    string[] docs = ["terms.txt", "sdk.txt"];
    string path = Path.Combine(dir.FullName, docs[1]);
    File.WriteAllText(Path.Combine(dir.FullName, docs[0]), "Test terms");
    File.WriteAllText(path, "Test SDK");
    string current = ConsentRecord.Fingerprint(dir.FullName, docs);
    Check(!record.Matches(current), "fresh profile");
    record.Save(current);
    Check(new ConsentRecord(dir.FullName).Matches(current), "restart with identical terms");
    File.WriteAllText(path, "Updated SDK");
    Check(!record.Matches(ConsentRecord.Fingerprint(dir.FullName, docs)), "changed terms");
    File.WriteAllText(Path.Combine(dir.FullName, "terms.accepted"), "incomplete");
    Check(!record.Matches(current), "invalid record");
    File.WriteAllText(path, "");
    try { ConsentRecord.Fingerprint(dir.FullName, docs); throw new Exception("empty document accepted"); }
    catch (InvalidDataException) { Check(true, "empty document"); }
    File.Delete(path);
    try { ConsentRecord.Fingerprint(dir.FullName, docs); throw new Exception("missing document accepted"); }
    catch (FileNotFoundException) { Check(true, "missing document"); }
}
finally
{
    foreach (var file in dir.GetFiles()) file.Delete();
    dir.Delete();
}
