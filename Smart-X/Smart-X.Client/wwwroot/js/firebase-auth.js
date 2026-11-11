// ═══════════════════════════════════════════════════════════
// Smart-X Firebase Auth Bridge — Safe Load
// ═══════════════════════════════════════════════════════════

window.smartXAuth = window.smartXAuth || {
    signInWithGoogle: async () => ({ success: false, error: "Firebase not loaded" }),
    signOut: async () => ({ success: false }),
    getCurrentUser: () => null
};

try {
    const { initializeApp } = await import("https://www.gstatic.com/firebasejs/10.12.0/firebase-app.js");
    const { getAuth, signInWithPopup, GoogleAuthProvider, signOut } = await import("https://www.gstatic.com/firebasejs/10.12.0/firebase-auth.js");

    const firebaseConfig = {
        apiKey: "AIzaSyBjzrDgYiR9dGAArF9Xn7wzTV1JLdzXSKQ",
        authDomain: "smart-x-gateway-d97f1.firebaseapp.com",
        projectId: "smart-x-gateway-d97f1",
        storageBucket: "smart-x-gateway-d97f1.firebasestorage.app",
        messagingSenderId: "1066278368081",
        appId: "1:1066278368081:web:f89711b598123c80981970"
    };

    const app = initializeApp(firebaseConfig);
    const auth = getAuth(app);
    const provider = new GoogleAuthProvider();

    window.smartXAuth = {
        signInWithGoogle: async () => {
            try {
                const result = await signInWithPopup(auth, provider);
                return {
                    success: true,
                    uid: result.user.uid,
                    email: result.user.email,
                    displayName: result.user.displayName
                };
            } catch (err) {
                return { success: false, error: err.message };
            }
        },
        signOut: async () => {
            try { await signOut(auth); return { success: true }; }
            catch (err) { return { success: false, error: err.message }; }
        },
        getCurrentUser: () => {
            const user = auth.currentUser;
            if (!user) return null;
            return { uid: user.uid, email: user.email, displayName: user.displayName };
        }
    };

    console.log("Firebase loaded");
} catch (err) {
    console.error("Firebase failed to load:", err);
}