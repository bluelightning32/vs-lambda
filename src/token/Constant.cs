using System;
using System.Collections.Generic;
using System.Text;

using Lambda.Network;

namespace Lambda.Token;

public class Constant(NodePos pos, string[] imports, string term) : ConstructRoot {
  public readonly NodePos Pos = pos;
  private readonly string[] _imports = imports;
  public readonly string Term = term;
  public override IReadOnlyList<NodePos> Blocks => [Pos];

  public override IReadOnlyList<NodePos> ScopeMatchConnectors =>
      [];

  public override ConstructRoot Construct => this;

  public override IReadOnlyList<Token> Children { get => []; }

  public override string Name { get; } = CreateName(term);

  static readonly private char[] NameStopAt = [' '];

  private static string CreateName(string term) {
    int stop = term.IndexOfAny(NameStopAt);
    if (stop == -1) {
      return term;
    }
    if (stop == 0) {
      return "const";
    }
    return term[..stop];
  }

  public override void WriteConstruct(GraphvizEmitter state) {
    string name = state.GetName(this);
    StringBuilder label = new();
    label.Append("Constant");
    bool first = true;
    foreach (NodePos pos in Blocks) {
      if (first) {
        label.Append($"\\n{pos}");
        first = false;
      } else {
        label.Append($",\\n{pos}");
      }
    }
    state.WriteClusterHeader(name, label.ToString());

    state.WriteSubgraphNode(this);

    state.WriteClusterFooter();
  }

  public override void EmitConstruct(CoqEmitter emitter,
                                     bool app_needs_parens) {
    bool singleTerm = true;
    foreach (char c in Term) {
      if (!Char.IsLetterOrDigit(c)) {
        singleTerm = false;
        break;
      }
    }
    if (!singleTerm) {
      emitter.Write('(', this);
    }
    emitter.Write(Term, this);
    if (!singleTerm) {
      emitter.Write(')', this);
    }
  }

  public override void GatherConstructImports(CoqEmitter emitter) {
    emitter.AddImports(_imports, this);
  }
}
