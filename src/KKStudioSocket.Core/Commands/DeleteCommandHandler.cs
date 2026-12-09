using System;
using System.Linq;
using WebSocketSharp;
using Studio;
using KKStudioSocket.Models.Requests;
using KKStudioSocket.Models.Responses;

namespace KKStudioSocket.Commands
{
    public class DeleteCommandHandler : BaseCommandHandler
    {
        public DeleteCommandHandler(System.Action<string> sendCallback) : base(sendCallback) { }
        
        public void Handle(DeleteCommand cmd)
        {
            try
            {
                // Parameter validation
                if (cmd.id < 0)
                {
                    KKStudioSocketPlugin.Logger.LogWarning($"Invalid object ID: {cmd.id}");
                    SendErrorResponse($"Invalid object ID: {cmd.id}");
                    return;
                }

                // Find object
                var oci = Studio.Studio.Instance.dicInfo.Values
                    .FirstOrDefault(info => info.objectInfo.dicKey == cmd.id);

                if (oci == null)
                {
                    KKStudioSocketPlugin.Logger.LogWarning($"Object with ID {cmd.id} not found");
                    SendErrorResponse($"Object with ID {cmd.id} not found");
                    return;
                }

                // Deselect only nodes in the subtree before native deletion. The single-node
                // delete overload does not clear hashSelectNode, leaving destroyed UI references.
                var controller = Studio.Studio.Instance.m_TreeNodeCtrl;
                var root = oci.treeNodeObject;
                if (root == null || !root.enableDelete)
                {
                    SendErrorResponse("Object cannot be deleted");
                    return;
                }
                foreach (var selected in controller.selectNodes)
                {
                    if (selected == null) continue;
                    var ancestor = selected;
                    while (ancestor != null && ancestor != root) ancestor = ancestor.parent;
                    if (ancestor == root) controller.DeselectNode(selected);
                }
                controller.DeleteNode(root);
                if (Studio.Studio.Instance.dicInfo.Values.Any(info => info.objectInfo.dicKey == cmd.id))
                {
                    SendErrorResponse("Native deletion did not remove the object");
                    return;
                }

                KKStudioSocketPlugin.Logger.LogDebug($"Object {cmd.id} deleted successfully");
                SendSuccessResponse($"Object {cmd.id} deleted successfully");
            }
            catch (Exception ex)
            {
                KKStudioSocketPlugin.Logger.LogError($"Delete error: {ex}");
                SendErrorResponse($"Delete error: {ex.Message}");
            }
        }
        
        private void SendSuccessResponse(string message)
        {
            var response = new SuccessResponse { message = message };
            Send(Newtonsoft.Json.JsonConvert.SerializeObject(response));
        }
        
        private void SendErrorResponse(string message)
        {
            var response = new ErrorResponse(message);
            Send(Newtonsoft.Json.JsonConvert.SerializeObject(response));
        }
    }
}