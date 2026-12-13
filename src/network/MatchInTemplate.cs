namespace Lambda.Network;

using Lambda.Token;

public class MatchInTemplate(NodeAccessor accessor, Manager manager,
                             string face, NodeTemplate[] nodeTemplates)
    : CaseTemplate
(accessor, manager, face, nodeTemplates) {
  protected override Case CreateCase(TokenEmitter state, NodePos matchPos,
                                     Node[] nodes, string inventoryTerm) {
    Node matchNode = nodes[matchPos.NodeId];
    return state.AddMatchIn(matchNode.Source, matchPos, _scopeId, _face,
                            inventoryTerm);
  }
}
