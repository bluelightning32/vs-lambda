using System;
using System.Collections.Generic;
using System.Text;

using Lambda.Network;

namespace Lambda.Token;

public class Parameter(NodePos pos, ConstructRoot construct,
                       ParameterList parameters)
    : TermSource {
  public readonly NodePos Pos = pos;
  public override NodePos FirstBlock => Pos;

  public override IReadOnlyList<NodePos> Blocks => [Pos];

  public override IReadOnlyList<NodePos> ScopeMatchConnectors => [];

  private ConstructRoot _construct = construct;
  public override ConstructRoot Construct => _construct;

  readonly ParameterList _parameters = parameters;
  public TermInput Type;

  public override IReadOnlyList<Token> Children {
    get { return _parameters.GetChildrenAtLevel(_parameters.GetNext(this)); }
  }

  private string _name;
  public override string Name => _name ?? "parameter";

  public void SetName(string name) { _name = name; }

  public override void Dispose() {
    _construct?.Dispose();
    _construct = null;
    _parameters.Dispose();
    Type?.Dispose();
    Type = null;
    base.Dispose();
    GC.SuppressFinalize(this);
  }

  public void AddUnused(ConstructRoot constructRoot) {
    GetOrCreateResult().AddUnused(constructRoot);
  }

  private TermInput GetOrCreateResult() {
    _parameters.Result ??= new TermInput(
        "placeholder", _parameters.Parameters.Max.Blocks[0], _construct);
    return _parameters.Result;
  }

  public override void EmitExpression(CoqEmitter emitter,
                                      bool app_needs_parens) {
    emitter.Write(emitter.GetName(this), this);
  }

  public override void GetPreferredIdentifier(StringBuilder sb) {
    if (_name != null) {
      SanitizeIdentifier(_name, sb);
      return;
    }
    base.GetPreferredIdentifier(sb);
  }

  public override void GatherImports(CoqEmitter emitter) {}
}
