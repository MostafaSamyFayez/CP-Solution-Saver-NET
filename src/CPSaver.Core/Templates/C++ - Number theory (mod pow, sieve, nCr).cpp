#include <iostream>
#include <vector>

using namespace std;

using ll = long long;
const ll MOD = 1000000007LL;

ll gcd_(ll a, ll b) { return b == 0 ? a : gcd_(b, a % b); }
ll lcm_(ll a, ll b) { return a / gcd_(a, b) * b; }

// (base ^ exp) % mod in O(log exp)
ll power(ll base, ll exp, ll mod = MOD) {
    ll result = 1;
    base %= mod;
    while (exp > 0) {
        if (exp & 1) result = result * base % mod;
        base = base * base % mod;
        exp >>= 1;
    }
    return result;
}

// modular inverse; mod must be prime
ll inverse(ll a, ll mod = MOD) { return power(a, mod - 2, mod); }

// all primes <= n
vector<int> sieve(int n) {
    vector<bool> composite(n + 1, false);
    vector<int> primes;
    for (int i = 2; i <= n; i++) {
        if (composite[i]) continue;
        primes.push_back(i);
        for (ll j = (ll)i * i; j <= n; j += i) composite[(size_t)j] = true;
    }
    return primes;
}

// nCr % MOD for n <= MAXN (call initFactorials() once)
const int MAXN = 200000;
vector<ll> fact, invFact;
void initFactorials() {
    fact.assign(MAXN + 1, 1);
    invFact.assign(MAXN + 1, 1);
    for (int i = 1; i <= MAXN; i++) fact[i] = fact[i - 1] * i % MOD;
    invFact[MAXN] = inverse(fact[MAXN]);
    for (int i = MAXN; i > 0; i--) invFact[i - 1] = invFact[i] * i % MOD;
}
ll nCr(int n, int r) {
    if (r < 0 || r > n) return 0;
    return fact[n] * invFact[r] % MOD * invFact[n - r] % MOD;
}

int main() {
    ios_base::sync_with_stdio(false);
    cin.tie(nullptr);

    return 0;
}
