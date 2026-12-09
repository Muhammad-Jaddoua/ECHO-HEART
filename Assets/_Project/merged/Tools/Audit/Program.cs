#if !UNITY_5_3_OR_NEWER
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class Program
{
    private static string Namespace(SyntaxNode node) => string.Join(".",node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n=>n.Name.ToString()));
    private static int Main(string[] args)
    {
        string root=Path.GetFullPath(args[0]);
        var errors=new List<string>();
        int files=0,references=0;
        foreach(bool editor in new[]{false,true})
        {
            var options=new CSharpParseOptions(LanguageVersion.CSharp9,preprocessorSymbols:editor?new[]{"UNITY_EDITOR","UNITY_5_3_OR_NEWER"}:new[]{"UNITY_5_3_OR_NEWER"});
            var parsed=Directory.GetFiles(Path.Combine(root,"Assets/_Project"),"*.cs",SearchOption.AllDirectories)
                .Where(p=>!p.Contains("/bin/")&&!p.Contains("/obj/"))
                .Select(p=>(Path:p,Root:CSharpSyntaxTree.ParseText(File.ReadAllText(p),options,p).GetCompilationUnitRoot())).ToArray();
            var types=new Dictionary<string,HashSet<string>>();
            foreach(var src in parsed)
                foreach(var type in src.Root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Where(t=>!t.Ancestors().OfType<BaseTypeDeclarationSyntax>().Any()))
                {
                    string ns=Namespace(type),name=type.Identifier.ValueText;
                    if(!ns.StartsWith("Echoheart."))continue;
                    if(!types.ContainsKey(name))types[name]=new HashSet<string>();
                    types[name].Add(ns);
                }
            foreach(var src in parsed.Where(p=>p.Path.Contains("/merged/")||p.Path.EndsWith("/SessionPolicyV13.cs")||p.Path.EndsWith("/SessionFlowV13.cs")||p.Path.EndsWith("/PlayerMotor.cs")||p.Path.EndsWith("/WorldAudioV15.cs")||p.Path.EndsWith("/MainNavigationV14.cs")))
            {
                files++;
                errors.AddRange(src.Root.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).Select(d=>d.ToString()));
                foreach(var id in src.Root.DescendantNodes().OfType<IdentifierNameSyntax>())
                {
                    if(!types.TryGetValue(id.Identifier.ValueText,out var ns))continue;
                    if(id.Ancestors().OfType<UsingDirectiveSyntax>().Any()||id.Parent is QualifiedNameSyntax||id.Parent is AliasQualifiedNameSyntax)continue;
                    if(id.Parent is MemberAccessExpressionSyntax access&&access.Name==id)continue;
                    if(id.Parent is AssignmentExpressionSyntax a&&a.Right==id&&id.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault()?.Members.OfType<MethodDeclarationSyntax>().Any(m=>m.Identifier.ValueText==id.Identifier.ValueText)==true)continue;
                    references++;
                    var visible=src.Root.Usings.Concat(id.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().SelectMany(n=>n.Usings)).Where(u=>u.Name!=null).Select(u=>u.Name.ToString()).Append(Namespace(id));
                    if(!ns.Overlaps(visible))errors.Add(id.GetLocation()+": missing namespace for "+id.Identifier.ValueText);
                }
            }
        }
        foreach(string error in errors)Console.Error.WriteLine(error);
        Console.WriteLine((errors.Count==0?"PASS":"FAIL")+": "+files+" source/configuration checks, "+references+" project-type references, "+errors.Count+" syntax/import findings. Unity API binding and runtime are not tested.");
        return errors.Count==0?0:1;
    }
}
#endif
