using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace MOPS.SmartConcrete.Agents
{
    public sealed record AgentCall<T>(bool Success, T? Value, string? Error);

    // apelurile către planificator, aprovizionare și evenimente
    public class PlanningAgentClient : ITransientDependency
    {
        private readonly AgentAnalysisService _analysis;

        public PlanningAgentClient(AgentAnalysisService analysis)
        {
            _analysis = analysis;
        }

        internal Task<AgentCall<LookaheadResponseJson>> LookaheadAsync(LookaheadRequestJson request) =>
            PostAsync<LookaheadRequestJson, LookaheadResponseJson>("/plan/lookahead", request);

        internal Task<AgentCall<SupplyPlanResponseJson>> PlanSupplyAsync(SupplyPlanRequestJson request) =>
            PostAsync<SupplyPlanRequestJson, SupplyPlanResponseJson>("/supply/plan?fallback=true", request);

        internal Task<AgentCall<SupplierReplyResponseJson>> ParseSupplierReplyAsync(SupplierReplyRequestJson request) =>
            PostAsync<SupplierReplyRequestJson, SupplierReplyResponseJson>("/supply/reply?fallback=true", request);

        internal Task<AgentCall<EventAssessResponseJson>> AssessEventAsync(EventAssessRequestJson request) =>
            PostAsync<EventAssessRequestJson, EventAssessResponseJson>("/events/assess?fallback=true", request);

        private async Task<AgentCall<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request)
        {
            try
            {
                var http = await AgentAnalysisService.AgentClient.PostAsJsonAsync(_analysis.ServiceUrl + path, request, AgentAnalysisService.SnakeCase);
                if (!http.IsSuccessStatusCode)
                    return new AgentCall<TResponse>(false, default, $"Serviciul de agenți a răspuns {(int)http.StatusCode}: {await http.Content.ReadAsStringAsync()}");
                var value = await http.Content.ReadFromJsonAsync<TResponse>(AgentAnalysisService.SnakeCase);
                return value == null
                    ? new AgentCall<TResponse>(false, default, "Răspuns gol de la serviciul de agenți.")
                    : new AgentCall<TResponse>(true, value, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return new AgentCall<TResponse>(false, default, $"Serviciul de agenți nu răspunde ({ex.Message}). Porniți-l din python/agents.");
            }
        }
    }
}
