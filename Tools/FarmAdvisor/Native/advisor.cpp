#include "llama.h"

#include <algorithm>
#include <cstdint>
#include <cstring>
#include <memory>
#include <mutex>
#include <string>
#include <vector>

#ifdef _WIN32
#define ADVISOR_EXPORT extern "C" __declspec(dllexport)
#else
#define ADVISOR_EXPORT extern "C" __attribute__((visibility("default")))
#endif

namespace {
constexpr int context_size = 1024;
constexpr int max_reply_tokens = 72;
std::mutex model_lock;
std::unique_ptr<llama_model, decltype(&llama_model_free)> model(nullptr, llama_model_free);
std::string active_path;
// Owned by the loaded model. Contexts opt in to the adapter per request.
llama_adapter_lora * planting_adapter = nullptr;
std::string active_adapter_path;

// The caller holds model_lock throughout loading and inference.
int prepare(const char * path, const char * adapter_path) {
    static const bool initialized = [] { llama_backend_init(); return true; }();
    (void) initialized;

    if (!model || active_path != path) {
        planting_adapter = nullptr;
        active_adapter_path.clear();
        model.reset();
        auto parameters = llama_model_default_params();
        parameters.n_gpu_layers = 0;
        parameters.use_mmap = true;
        model.reset(llama_model_load_from_file(path, parameters));
        if (!model) return -2;
        active_path = path;
    }

    if (adapter_path && (!planting_adapter || active_adapter_path != adapter_path)) {
        if (planting_adapter) llama_adapter_lora_free(planting_adapter);
        planting_adapter = llama_adapter_lora_init(model.get(), adapter_path);
        if (!planting_adapter) return -9;
        active_adapter_path = adapter_path;
    }
    return 0;
}

int generate(const char * path, const char * adapter_path, const char * prompt, char * output, int capacity, int threads) {
    std::lock_guard<std::mutex> guard(model_lock);
    const int status = prepare(path, adapter_path);
    if (status != 0) return status;
    auto parameters = llama_context_default_params();
    parameters.n_ctx = context_size;
    parameters.n_batch = context_size;
    parameters.n_threads = threads;
    parameters.n_threads_batch = threads;
    std::unique_ptr<llama_context, decltype(&llama_free)> context(
        llama_init_from_model(model.get(), parameters), llama_free);
    if (!context) return -3;
    if (adapter_path && llama_set_adapter_lora(context.get(), planting_adapter, 1.0f) != 0) return -10;

    const auto * vocab = llama_model_get_vocab(model.get());
    std::vector<llama_token> tokens(context_size);
    const int count = llama_tokenize(vocab, prompt, static_cast<int>(std::strlen(prompt)),
        tokens.data(), static_cast<int>(tokens.size()), false, true);
    if (count < 1 || count + max_reply_tokens > context_size) return -4;
    if (llama_decode(context.get(), llama_batch_get_one(tokens.data(), count)) != 0) return -5;

    std::unique_ptr<llama_sampler, decltype(&llama_sampler_free)> sampler(
        llama_sampler_init_greedy(), llama_sampler_free);
    if (!sampler) return -6;

    std::string answer;
    for (int i = 0; i < max_reply_tokens; ++i) {
        llama_token token = llama_sampler_sample(sampler.get(), context.get(), -1);
        if (llama_vocab_is_eog(vocab, token)) break;
        char piece[256];
        const int length = llama_token_to_piece(vocab, token, piece, sizeof(piece), 0, false);
        if (length < 0) return -7;
        if (answer.size() + static_cast<size_t>(length) >= static_cast<size_t>(capacity)) break;
        answer.append(piece, length);
        if (llama_decode(context.get(), llama_batch_get_one(&token, 1)) != 0) return -5;
    }

    std::memcpy(output, answer.data(), answer.size());
    output[answer.size()] = '\0';
    return static_cast<int>(answer.size());
}
}

ADVISOR_EXPORT int sunvale_preload(const char * path, const char * adapter_path) {
    if (!path || !adapter_path) return -1;
    try {
        std::lock_guard<std::mutex> guard(model_lock);
        return prepare(path, adapter_path);
    } catch (...) {
        return -8;
    }
}

ADVISOR_EXPORT int sunvale_generate(const char * path, const char * prompt, char * output, int capacity, int threads) {
    if (!path || !prompt || !output || capacity < 2) return -1;
    try {
        return generate(path, nullptr, prompt, output, capacity, std::max(1, std::min(threads, 4)));
    } catch (...) {
        return -8;
    }
}

ADVISOR_EXPORT int sunvale_generate_with_adapter(
    const char * path, const char * adapter_path, const char * prompt, char * output, int capacity, int threads) {
    if (!path || !adapter_path || !prompt || !output || capacity < 2) return -1;
    try {
        return generate(path, adapter_path, prompt, output, capacity, std::max(1, std::min(threads, 4)));
    } catch (...) {
        return -8;
    }
}
