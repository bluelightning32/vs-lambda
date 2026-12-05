using System;

using Lambda.Network;

namespace Lambda.Token;

public class InvalidFormatException(NodePos[] nodes, string message) : Exception(message) {
  public readonly NodePos[] Nodes = nodes;
}