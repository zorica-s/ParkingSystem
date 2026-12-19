import { useState } from 'react';
import { StatusBar } from 'expo-status-bar';
import LoginScreen from './src/screens/LoginScreen';
import HomeScreen from './src/screens/HomeScreen';
import ScanScreen from './src/screens/ScanScreen';
import ConfirmScreen from './src/screens/ConfirmScreen';
import ResultScreen from './src/screens/ResultScreen';

// Bank mobile app of the buyer (QR payment): log in → scan the QR code → confirm → result.
// The token is kept only in memory, so after closing the app the user logs in again.
export default function App() {
  const [token, setToken] = useState(null);
  const [ownerName, setOwnerName] = useState('');
  const [screen, setScreen] = useState('home');   // home, scan, confirm, result
  const [qrText, setQrText] = useState('');
  const [result, setResult] = useState(null);

  function showConfirm(text) {
    setQrText(text);
    setScreen('confirm');
  }

  function logout() {
    setToken(null);
    setScreen('home');
  }

  let content;
  if (!token) {
    content = <LoginScreen onLogin={(newToken, name) => { setToken(newToken); setOwnerName(name); }} />;
  } else if (screen === 'scan') {
    content = <ScanScreen onScanned={showConfirm} onCancel={() => setScreen('home')} />;
  } else if (screen === 'confirm') {
    content = (
      <ConfirmScreen
        token={token}
        qrText={qrText}
        onPaid={(paymentResult) => { setResult(paymentResult); setScreen('result'); }}
        onCancel={() => setScreen('home')}
      />
    );
  } else if (screen === 'result') {
    content = <ResultScreen result={result} onBack={() => setScreen('home')} />;
  } else {
    content = (
      <HomeScreen
        token={token}
        ownerName={ownerName}
        onScan={() => setScreen('scan')}
        onQrText={showConfirm}
        onLogout={logout}
      />
    );
  }

  return (
    <>
      {content}
      <StatusBar style="light" />
    </>
  );
}
